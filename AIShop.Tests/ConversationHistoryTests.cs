using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AIShop.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
namespace AIShop.Tests;
public class ConversationHistoryTests {
 sealed class FakeProvider:HttpMessageHandler {
  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct){
   using var body=JsonDocument.Parse(await r.Content!.ReadAsStringAsync(ct));using var input=JsonDocument.Parse(body.RootElement.GetProperty("messages")[1].GetProperty("content").GetString()!);var q=input.RootElement.GetProperty("question").GetString()!;
   if(q.Contains("בחרנו"))throw new InvalidOperationException("Recall after navigation must not search the provider");
   object selection=q.Contains("עכבר")?new{intent="recommend",productIds=new[]{20},productType="mouse",maxBudget=3000,message="עכבר מהחנות"}:new{intent="recommend",productIds=new[]{1},productType="laptop",maxBudget=4000,message="זו אפשרות מהחנות."};
   return new HttpResponseMessage(HttpStatusCode.OK){Content=System.Net.Http.Json.JsonContent.Create(new{choices=new[]{new{message=new{content=JsonSerializer.Serialize(selection)}}}})};
  }
 }
 sealed class Factory:ShopFactory {protected override void ConfigureWebHost(IWebHostBuilder b){base.ConfigureWebHost(b);b.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?>{{"AI:Provider","OpenAICompatible"},{"AI:Endpoint","https://api.groq.com/openai/v1/chat/completions"},{"AI:ApiKey","test-only"}}));b.ConfigureServices(s=>s.AddHttpClient<AiShoppingService>().ConfigurePrimaryHttpMessageHandler(()=>new FakeProvider()));}}
 static string Token(string html)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
 [Fact]public async Task CatalogNavigationRetainsTranscriptAndClearOnlyClearsCurrentSession(){using var f=new Factory();using var c=f.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});var page=await c.GetStringAsync("/Assistant");c.DefaultRequestHeaders.Add("RequestVerificationToken",Token(page));var ask=await c.PostAsync("/Assistant/Ask",new StringContent("{\"question\":\"מחשב עד 4000\"}",Encoding.UTF8,"application/json"));Assert.Equal(HttpStatusCode.OK,ask.StatusCode);await c.GetStringAsync("/Products");await c.GetStringAsync("/Assistant");var response=await c.GetAsync("/Assistant/History");Assert.Contains("no-store",response.Headers.CacheControl!.ToString());using var history=JsonDocument.Parse(await response.Content.ReadAsStringAsync());var turn=Assert.Single(history.RootElement.GetProperty("turns").EnumerateArray());Assert.Equal("מחשב עד 4000",turn.GetProperty("question").GetString());Assert.Single(turn.GetProperty("reply").GetProperty("products").EnumerateArray());using var other=f.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("https://localhost")});using var empty=JsonDocument.Parse(await other.GetStringAsync("/Assistant/History"));Assert.Empty(empty.RootElement.GetProperty("turns").EnumerateArray());var clear=await c.PostAsync("/Assistant/Clear",new StringContent("{}",Encoding.UTF8,"application/json"));Assert.Equal(HttpStatusCode.OK,clear.StatusCode);using var cleared=JsonDocument.Parse(await c.GetStringAsync("/Assistant/History"));Assert.Empty(cleared.RootElement.GetProperty("turns").EnumerateArray());}

 [Fact]public async Task LaptopAndMouseTotalSurvivesCatalogNavigation(){using var f=new Factory();using var c=f.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});c.DefaultRequestHeaders.Add("RequestVerificationToken",Token(await c.GetStringAsync("/Assistant")));
  async Task<JsonDocument> Ask(string q){var r=await c.PostAsync("/Assistant/Ask",new StringContent(JsonSerializer.Serialize(new{question=q}),Encoding.UTF8,"application/json"));Assert.Equal(HttpStatusCode.OK,r.StatusCode);return JsonDocument.Parse(await r.Content.ReadAsStringAsync());}
  using var first=await Ask("מחפשת מחשב נייד מחיר מקסימום 3000");using var budget=await Ask("כמה כסף נשאר לי מתוך ה־3000? תציע עכבר במלאי שלא יחרוג מהתקציב הכולל.");Assert.Contains("2,619.00",budget.RootElement.GetProperty("message").GetString());
  await c.GetStringAsync("/Products");await c.GetStringAsync("/Assistant");using var history=JsonDocument.Parse(await c.GetStringAsync("/Assistant/History"));Assert.Equal(2,history.RootElement.GetProperty("turns").GetArrayLength());
  using var recall=await Ask("מה המחשב והעכבר שבחרנו, וכמה הם עולים יחד?");Assert.Contains("2,619.00",recall.RootElement.GetProperty("message").GetString());Assert.Contains("381.00",recall.RootElement.GetProperty("message").GetString());Assert.Equal(2,recall.RootElement.GetProperty("products").GetArrayLength());
  await c.PostAsync("/Assistant/Clear",new StringContent("{}",Encoding.UTF8,"application/json"));using var cleared=await Ask("מה המחשב והעכבר שבחרנו, וכמה הם עולים יחד?");Assert.Empty(cleared.RootElement.GetProperty("products").EnumerateArray());
 }
}
