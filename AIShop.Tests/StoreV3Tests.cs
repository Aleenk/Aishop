using System.Net;
using System.Text.RegularExpressions;
using AIShop.Models;
using AIShop.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;
namespace AIShop.Tests;
public class StoreV3Tests
{
 static string Token(string html)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
 [Fact] public async Task AdminLoginGoesToManagementAndCannotBuy(){
  using var factory=new ShopFactory();using var c=factory.CreateClient(new(){BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});
  var login=await c.GetStringAsync("/Account/Login");var result=await c.PostAsync("/Account/Login",new FormUrlEncodedContent(new Dictionary<string,string>{{"Email","manager@aishop.example"},{"Password","Manager-482!"},{"ReturnUrl","/Cart"},{"__RequestVerificationToken",Token(login)}}));
  Assert.Equal("/Admin",result.Headers.Location!.ToString());
  var html=await c.GetStringAsync("/Admin");Assert.Contains("admin-sidebar",html);Assert.DoesNotContain("href=\"/Cart\"",html);Assert.DoesNotContain("href=\"/Orders\"",html);
  foreach(var path in new[]{"/","/Cart","/Checkout"})Assert.Equal("/Admin",(await c.GetAsync(path)).Headers.Location!.ToString());
  Assert.Equal(HttpStatusCode.OK,(await c.GetAsync("/Admin/AssistantSettings")).StatusCode);
  var blocked=await c.PostAsync("/Cart/Add",new FormUrlEncodedContent(new Dictionary<string,string>{{"id","1"},{"quantity","1"},{"__RequestVerificationToken",Token(html)}}));Assert.Equal("/Admin",blocked.Headers.Location!.ToString());
  var payment=await c.PostAsync("/Checkout/Confirm",new FormUrlEncodedContent(new Dictionary<string,string>{{"checkoutId",Guid.NewGuid().ToString()},{"outcome","success"},{"__RequestVerificationToken",Token(html)}}));Assert.Equal("/Admin",payment.Headers.Location!.ToString());

 }
 [Fact] public async Task StoreCategoriesAndAuthPagesRender(){
  using var factory=new ShopFactory();using var c=factory.CreateClient(new(){BaseAddress=new Uri("https://localhost")});
  var html=await c.GetStringAsync("/");Assert.Contains("/images/store-v3/phones.png",html);Assert.DoesNotContain("category-icon",html);
  var login=await c.GetStringAsync("/Account/Login");Assert.Contains("auth-page",login);Assert.DoesNotContain("search-strip",login);
  var assistant=await c.GetStringAsync("/Assistant");Assert.Contains("chat-workspace",assistant);Assert.Contains("data-configured=\"false\"",assistant);
 }
 [Fact] public async Task ApiKeyIsEncryptedAndNeverIncludedInPublicForm(){
  var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".protected");try{
   var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"AI:SettingsPath",path}}).Build();var store=new AiSettingsStore(config,new EphemeralDataProtectionProvider());
   await store.SaveAsync(new(){Provider="Gemini",Model="available-model",ApiKey="private-key-for-unit-test"});
   Assert.DoesNotContain("private-key-for-unit-test",await File.ReadAllTextAsync(path));Assert.Null(store.PublicForm().ApiKey);Assert.Equal("private-key-for-unit-test",store.Snapshot()["AI:ApiKey"]);Assert.True(store.IsConfigured);
   await store.SaveAsync(new(){Provider="Gemini",Model="another-model"});Assert.Equal("private-key-for-unit-test",store.Snapshot()["AI:ApiKey"]);
  }finally{if(File.Exists(path))File.Delete(path);}
 }
 [Fact] public async Task SettingsFormBindsModelNameWithoutExposingKey(){
  using var f=new ShopFactory();using var c=f.CreateClient(new(){BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});
  var html=await c.GetStringAsync("/Account/Login");await c.PostAsync("/Account/Login",new FormUrlEncodedContent(new Dictionary<string,string>{{"Email","manager@aishop.example"},{"Password","Manager-482!"},{"__RequestVerificationToken",Token(html)}}));
  html=await c.GetStringAsync("/Admin/AssistantSettings");var response=await c.PostAsync("/Admin/AssistantSettings",new FormUrlEncodedContent(new Dictionary<string,string>{{"Provider","Gemini"},{"Model","unit-test-model"},{"ApiKey","unit-private-secret"},{"__RequestVerificationToken",Token(html)}}));Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
  html=await c.GetStringAsync("/Admin/AssistantSettings");Assert.Contains("unit-test-model",html);Assert.DoesNotContain("unit-private-secret",html);
 }
 [Theory][InlineData("טלפונים חכמים","phones")][InlineData("מחשבים ניידים","laptops")][InlineData("אוזניות","headphones")][InlineData("אביזרים","accessories")]
 public void CategoryArtworkMatchesCategory(string category,string expected)=>Assert.Equal($"/images/store-v3/{expected}.png",CatalogArt.CategoryImage(category));
 [Fact] public async Task AnonymousCannotSaveAiSettings(){using var f=new ShopFactory();using var c=f.CreateClient(new(){BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});var response=await c.GetAsync("/Admin/AssistantSettings");Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);Assert.Contains("/Account/Login",response.Headers.Location!.ToString());}
}
