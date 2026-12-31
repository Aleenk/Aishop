using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;
namespace AIShop.Tests;
public class ShopFactory : WebApplicationFactory<Program>
{
    readonly string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing"); builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DatabaseProvider"] = "Sqlite",
            ["ConnectionStrings:Sqlite"] = $"Data Source={path};Pooling=False",
            ["SeedAdmin:Email"] = "manager@aishop.example",
            ["SeedAdmin:Password"] = "Manager-482!",
            ["AI:ApiKey"] = null, ["AI:SettingsPath"] = Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".protected")
        }));
    }
    protected override void Dispose(bool disposing) { base.Dispose(disposing); if (disposing) { try { File.Delete(path); } catch (IOException) { } } }
}
public class WebTests : IClassFixture<ShopFactory>
{
    readonly ShopFactory factory; public WebTests(ShopFactory f) { factory = f; }
    HttpClient Client() => factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    static string Field(string html, string name) { var m = Regex.Match(html, "<input[^>]*name=\"" + Regex.Escape(name) + "\"[^>]*value=\"([^\"]*)\""); Assert.True(m.Success, $"Missing field {name}"); return WebUtility.HtmlDecode(m.Groups[1].Value); }
    static async Task<HttpResponseMessage> Post(HttpClient c, string get, string post, Dictionary<string, string> fields) { var html = await c.GetStringAsync(get); fields["__RequestVerificationToken"] = Field(html, "__RequestVerificationToken"); return await c.PostAsync(post, new FormUrlEncodedContent(fields)); }
    [Fact] public async Task CatalogDetailsAndGuestAuthorization() { using var c = Client(); Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/Products")).StatusCode); Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/Products/Details/1")).StatusCode); Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/Products/Details/99999")).StatusCode); var admin = await c.GetAsync("/Admin"); Assert.Equal(HttpStatusCode.Redirect, admin.StatusCode); Assert.Contains("/Account/Login", admin.Headers.Location!.ToString()); Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync("/Cart/Add", new FormUrlEncodedContent(new Dictionary<string, string> { { "id", "1" } }))).StatusCode); }
    [Fact]
    public async Task RegistrationCheckoutFailureSuccessReplayAndOrderOwnership()
    {
        using var c = Client(); string email = "noa." + Guid.NewGuid().ToString("N") + "@example.com";
        var signup = await Post(c, "/Account/Register", "/Account/Register", new() { { "FullName", "נועה לוי" }, { "Email", email }, { "Password", "Example-482!" }, { "ConfirmPassword", "Example-482!" } }); Assert.Equal(HttpStatusCode.Redirect, signup.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await c.GetAsync("/Admin")).StatusCode);
        var add = await Post(c, "/Products/Details/1", "/Cart/Add", new() { { "id", "1" }, { "quantity", "1" } }); Assert.Equal(HttpStatusCode.Redirect, add.StatusCode);
        var quote = await c.GetStringAsync("/Checkout"); var id = Field(quote, "checkoutId"); var token = Field(quote, "__RequestVerificationToken");
        var fail = await c.PostAsync("/Checkout/Confirm", new FormUrlEncodedContent(new Dictionary<string, string> { { "checkoutId", id }, { "outcome", "failure" }, {"CustomerName","Test Customer"},{"CustomerPhone","0501234567"},{"City","Test City"},{"Street","Test Street"},{"HouseNumber","1"}, { "__RequestVerificationToken", token } })); Assert.Contains("/Cart", fail.Headers.Location!.ToString());
        quote = await c.GetStringAsync("/Checkout"); id = Field(quote, "checkoutId"); token = Field(quote, "__RequestVerificationToken");
        var body = new Dictionary<string, string> { { "checkoutId", id }, { "outcome", "success" }, {"CustomerName","Test Customer"},{"CustomerPhone","0501234567"},{"City","Test City"},{"Street","Test Street"},{"HouseNumber","1"}, { "__RequestVerificationToken", token } };
        var success = await c.PostAsync("/Checkout/Confirm", new FormUrlEncodedContent(body)); Assert.Equal(HttpStatusCode.Redirect, success.StatusCode); Assert.Contains("/Orders/Details/", success.Headers.Location!.ToString()); var location = success.Headers.Location;
        var replay = await c.PostAsync("/Checkout/Confirm", new FormUrlEncodedContent(body)); Assert.Equal(location, replay.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync(location)).StatusCode);
        using var other = Client(); var register = await Post(other, "/Account/Register", "/Account/Register", new() { { "FullName", "שירה כהן" }, { "Email", "shira." + Guid.NewGuid().ToString("N") + "@example.com" }, { "Password", "Example-482!" }, { "ConfirmPassword", "Example-482!" } }); Assert.Equal(HttpStatusCode.Redirect, register.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(location)).StatusCode);
    }
    [Fact] public async Task CashCheckoutAdminCollectionAndDeliveryRemainSeparate() {
        using var customer=Client();
        await Post(customer,"/Account/Register","/Account/Register",new(){{"FullName","Cash Customer"},{"Email","cash."+Guid.NewGuid().ToString("N")+"@example.com"},{"Password","Example-482!"},{"ConfirmPassword","Example-482!"}});
        await Post(customer,"/Products/Details/1","/Cart/Add",new(){{"id","1"},{"quantity","1"}});
        var quote=await customer.GetStringAsync("/Checkout");
        var fields=new Dictionary<string,string>{{"checkoutId",Field(quote,"checkoutId")},{"outcome","success"},{"CustomerName","Cash Customer"},{"CustomerPhone","0501234567"},{"City","Test City"},{"Street","Test Street"},{"HouseNumber","7"},{"PaymentMethod","Cash"},{"FulfillmentMethod","HomeDelivery"},{"__RequestVerificationToken",Field(quote,"__RequestVerificationToken")}};
        var response=await customer.PostAsync("/Checkout/Confirm",new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);var location=response.Headers.Location!.ToString();int id=int.Parse(location.Split('/').Last());
        var page=WebUtility.HtmlDecode(await customer.GetStringAsync(location));Assert.Contains("ממתין לגבייה",page);Assert.Contains("Test Street 7",page);
        var denied=await Post(customer,"/Orders","/Admin/CollectCash",new(){{"id",id.ToString()}});Assert.Equal(HttpStatusCode.Redirect,denied.StatusCode);
        using var admin=Client();await Post(admin,"/Account/Login","/Account/Login",new(){{"Email","manager@aishop.example"},{"Password","Manager-482!"}});
        Assert.Equal(HttpStatusCode.OK,(await admin.GetAsync("/Admin/Fulfillment")).StatusCode);
        await Post(admin,"/Admin/Orders","/Admin/Status",new(){{"id",id.ToString()},{"status","Delivered"}});
        page=WebUtility.HtmlDecode(await customer.GetStringAsync(location));Assert.DoesNotContain("נמסרה",page);
        await Post(admin,"/Admin/Orders","/Admin/CollectCash",new(){{"id",id.ToString()}});
        await Post(admin,"/Admin/Orders","/Admin/CollectCash",new(){{"id",id.ToString()}});
        await Post(admin,"/Admin/Orders","/Admin/Status",new(){{"id",id.ToString()},{"status","Delivered"}});
        page=WebUtility.HtmlDecode(await customer.GetStringAsync(location));Assert.Contains("נמסרה",page);Assert.Contains("סומנה גבייה",page);
    }
    [Fact] public async Task AiUnavailableReturnsJsonAndStoreStillWorks() { using var c = Client(); string page = await c.GetStringAsync("/Assistant"); c.DefaultRequestHeaders.Add("RequestVerificationToken", Field(page, "__RequestVerificationToken")); var result = await c.PostAsync("/Assistant/Ask", new StringContent("{\"question\":\"מחשב עד 4000\"}", System.Text.Encoding.UTF8, "application/json")); Assert.Equal(HttpStatusCode.ServiceUnavailable, result.StatusCode); Assert.Contains("message", await result.Content.ReadAsStringAsync()); Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/Products")).StatusCode); }
    [Fact] public async Task AdminScreensAreAvailableAfterLogin() { using var c = Client(); var login = await Post(c, "/Account/Login", "/Account/Login", new() { { "Email", "manager@aishop.example" }, { "Password", "Manager-482!" } }); Assert.Equal(HttpStatusCode.Redirect, login.StatusCode); foreach (var path in new[] { "/Admin", "/Admin/Create", "/Admin/Edit/1", "/Admin/Categories", "/Admin/Orders", "/Admin/Customers" }) Assert.Equal(HttpStatusCode.OK, (await c.GetAsync(path)).StatusCode); }
}
