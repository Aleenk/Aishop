using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AIShop.Data;
using AIShop.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
namespace AIShop.Tests;
public class AiOutcomeWebTests {
 sealed class Provider:HttpMessageHandler{protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=System.Net.Http.Json.JsonContent.Create(new{choices=new[]{new{message=new{content="{\"intent\":\"none\",\"productIds\":[],\"message\":\"אפשר לחפש מוצר, להשוות בין שני מוצרים או לשאול על המחיר והמפרט.\"}"}}}})});}
 sealed class Factory:ShopFactory{protected override void ConfigureWebHost(IWebHostBuilder b){base.ConfigureWebHost(b);b.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?>{{"AI:Provider","OpenAICompatible"},{"AI:Endpoint","https://api.groq.com/openai/v1/chat/completions"},{"AI:ApiKey","test-only"}}));b.ConfigureServices(s=>s.AddHttpClient<AiShoppingService>().ConfigurePrimaryHttpMessageHandler(()=>new Provider()));}}
 static async Task Init(HttpClient c){var html=await c.GetStringAsync("/Assistant");var token=WebUtility.HtmlDecode(Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);Assert.NotEmpty(token);c.DefaultRequestHeaders.Add("RequestVerificationToken",token);}
 static async Task<JsonDocument> Ask(HttpClient c,string question){var response=await c.PostAsync("/Assistant/Ask",new StringContent(JsonSerializer.Serialize(new{question}),Encoding.UTF8,"application/json"));Assert.Equal(HttpStatusCode.OK,response.StatusCode);Assert.Equal("application/json",response.Content.Headers.ContentType!.MediaType);return JsonDocument.Parse(await response.Content.ReadAsStringAsync());}
 [Fact]public async Task CustomerReportedQueriesReturnDistinctCorrectJsonOutcomesEvenWhenProviderMisclassifies(){using var f=new Factory();using var c=f.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});await Init(c);
  using var noMatch=await Ask(c,"אני מחפשת מחשב נייד עד 3000 שקל עם לפחות 16GB RAM.");Assert.Empty(noMatch.RootElement.GetProperty("products").EnumerateArray());Assert.Contains("לא נמצאו",noMatch.RootElement.GetProperty("message").GetString());
  using var positive=await Ask(c,"אני מחפשת מחשב נייד עד 4000 שקל עם לפחות 16GB RAM.");Assert.Equal(2,positive.RootElement.GetProperty("products").GetArrayLength());
  await c.PostAsync("/Assistant/Clear",new StringContent("{}",Encoding.UTF8,"application/json"));
  using var facts=await Ask(c,"מה המחיר וכמה יחידות יש במלאי של מחשב נייד לעבודה 15.6 אינץ׳?");Assert.Contains("3,290.00",facts.RootElement.GetProperty("message").GetString());Assert.Single(facts.RootElement.GetProperty("products").EnumerateArray());
  using var missing=await Ask(c,"מה דגם המעבד המדויק של המחשב הזה?");Assert.Contains("המידע אינו מופיע במפרט",missing.RootElement.GetProperty("message").GetString());Assert.Single(missing.RootElement.GetProperty("products").EnumerateArray());
  await c.PostAsync("/Assistant/Clear",new StringContent("{}",Encoding.UTF8,"application/json"));
  using var named=await Ask(c,"מה דגם המעבד המדויק של מחשב נייד לעבודה 15.6 אינץ׳?");Assert.Contains("המידע אינו מופיע במפרט",named.RootElement.GetProperty("message").GetString());
 }
 [Fact]public async Task HiddenProductDisappearsFromCatalogAndAiAndCanBeRestored(){using var f=new Factory();using var c=f.CreateClient(new(){BaseAddress=new Uri("https://localhost")});await Init(c);using var scope=f.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();var p=await db.Products.FindAsync(2);p!.IsHidden=true;await db.SaveChangesAsync();Assert.Equal(HttpStatusCode.NotFound,(await c.GetAsync("/Products/Details/2")).StatusCode);using var hidden=await Ask(c,"מה המעבד של מחשב נייד לעבודה 15.6 אינץ׳?");Assert.Empty(hidden.RootElement.GetProperty("products").EnumerateArray());using var recommendations=await Ask(c,"מחשב נייד עד 4000 עם לפחות 16GB RAM");Assert.DoesNotContain(recommendations.RootElement.GetProperty("products").EnumerateArray(),row=>row.GetProperty("id").GetInt32()==2);
  p.IsHidden=false;await db.SaveChangesAsync();Assert.Equal(HttpStatusCode.OK,(await c.GetAsync("/Products/Details/2")).StatusCode);using var restored=await Ask(c,"מה המעבד של מחשב נייד לעבודה 15.6 אינץ׳?");Assert.Equal(2,Assert.Single(restored.RootElement.GetProperty("products").EnumerateArray()).GetProperty("id").GetInt32());}
}
