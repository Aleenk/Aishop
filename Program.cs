using Microsoft.AspNetCore.DataProtection;
using AIShop.Data;
using AIShop.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<ApplicationDbContext>((services, o) =>
{
    var config = services.GetRequiredService<IConfiguration>();
    if (config["DatabaseProvider"] == "Sqlite") o.UseSqlite(config.GetConnectionString("Sqlite") ?? "Data Source=aishop-local.db");
    else o.UseSqlServer(config.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("DefaultConnection is required."));
});
builder.Services.AddDatabaseDeveloperPageExceptionFilter();
builder.Services.AddDefaultIdentity<IdentityUser>(o => { o.SignIn.RequireConfirmedAccount = false; o.Password.RequiredLength = 8; o.User.RequireUniqueEmail = true; })
 .AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.ConfigureApplicationCookie(o => { o.LoginPath = "/Account/Login"; o.AccessDeniedPath = "/Account/Denied"; o.Cookie.HttpOnly = true; o.Cookie.SameSite = SameSiteMode.Lax; o.Cookie.SecurePolicy = CookieSecurePolicy.Always; });
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o => { o.Cookie.HttpOnly = true; o.Cookie.IsEssential = true; o.Cookie.SecurePolicy = CookieSecurePolicy.Always; o.IdleTimeout = TimeSpan.FromHours(4); });
builder.Services.AddHttpContextAccessor();
builder.Services.AddDataProtection().SetApplicationName("AIShop.LocalStore");
builder.Services.AddScoped<AiSettingsStore>();
builder.Services.AddScoped<FulfillmentService>();
builder.Services.AddScoped<CartService>(); builder.Services.AddScoped<CheckoutService>(); builder.Services.AddScoped<ProductImages>();
builder.Services.AddHttpClient<AiShoppingService>(c => c.Timeout = TimeSpan.FromSeconds(20));
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (app.Configuration["DatabaseProvider"] == "Sqlite") await db.Database.EnsureCreatedAsync();
    await DbInitializer.InitializeAsync(db);
    await IdentitySeeder.InitializeAsync(scope.ServiceProvider, app.Configuration);
}
if (app.Environment.IsDevelopment()) app.UseMigrationsEndPoint(); else { app.UseExceptionHandler("/Home/Error"); app.UseHsts(); }
app.Use(async (context, next) =>
{
    if (context.Request.Path.Equals("/Identity/Account/Register", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Redirect("/Account/Register"); return;
    }
    await next();
});
app.UseHttpsRedirection(); app.UseStaticFiles(); app.UseRouting(); app.UseSession(); app.UseAuthentication(); app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}"); app.MapRazorPages(); app.Run();
public partial class Program { }
