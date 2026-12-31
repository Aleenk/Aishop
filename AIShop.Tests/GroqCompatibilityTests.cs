using System.Net;
using System.Text.Json;
using AIShop.Data;
using AIShop.Models;
using AIShop.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;
namespace AIShop.Tests;
public class GroqCompatibilityTests
{
 sealed class Handler(Func<HttpRequestMessage,Task<HttpResponseMessage>> send):HttpMessageHandler{protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken c)=>send(r);}
 static IConfiguration Config()=>new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"AI:Provider","OpenAICompatible"},{"AI:Endpoint","https://api.groq.com/openai/v1/chat/completions"},{"AI:Model","openai/gpt-oss-120b"},{"AI:ApiKey","unit-test-private-key"}}).Build();
 [Fact]public async Task HebrewIsCompactAndGroqOutputIsBounded(){
  using var c=new SqliteConnection("Data Source=:memory:");await c.OpenAsync();await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(c).Options);await db.Database.EnsureCreatedAsync();
  var laptops=new Category{Name="מחשבים ניידים"};var phones=new Category{Name="טלפונים חכמים"};db.Categories.AddRange(laptops,phones);await db.SaveChangesAsync();db.Products.AddRange(new Product{Name="מחשב ללימודים",Description="תיאור",Specifications="RAM: 16GB",ImageUrl="/images/product-placeholder.svg",CategoryId=laptops.Id,Price=100,StockQuantity=1},new Product{Name="טלפון",Description="תיאור",Specifications="RAM: 8GB",ImageUrl="/images/product-placeholder.svg",CategoryId=phones.Id,Price=100,StockQuantity=1});await db.SaveChangesAsync();
  var handler=new Handler(async request=>{using var body=JsonDocument.Parse(await request.Content!.ReadAsStringAsync());var root=body.RootElement;Assert.Equal(2048,root.GetProperty("max_completion_tokens").GetInt32());Assert.Equal("low",root.GetProperty("reasoning_effort").GetString());Assert.False(root.GetProperty("include_reasoning").GetBoolean());var prompt=root.GetProperty("messages")[1].GetProperty("content").GetString()!;Assert.Contains("מחשב",prompt);Assert.DoesNotContain("\\u05",prompt);using var data=JsonDocument.Parse(prompt);Assert.Single(data.RootElement.GetProperty("catalog").EnumerateArray());return new(HttpStatusCode.OK){Content=System.Net.Http.Json.JsonContent.Create(new{choices=new[]{new{message=new{content="{\"intent\":\"clarify\",\"clarification\":\"budget\"}"}}}})};});
  var reply=await new AiShoppingService(new HttpClient(handler),db,Config()).AskAsync("מחשב ללימודים",false,default);Assert.Contains("תקציב",reply.Message);
 }
 [Theory][InlineData(400,"provider_error")][InlineData(413,"request_size")][InlineData(429,"quota")][InlineData(503,"provider_error")]
 public async Task ProviderFailureShowsStatusButNeverRawBody(int status,string code){using var c=new SqliteConnection("Data Source=:memory:");await c.OpenAsync();await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(c).Options);await db.Database.EnsureCreatedAsync();var handler=new Handler(_=>Task.FromResult(new HttpResponseMessage((HttpStatusCode)status){Content=System.Net.Http.Json.JsonContent.Create(new{error=new{message="unit-test-private-key sensitive question",type="invalid_request_error"}})}));var error=await Assert.ThrowsAsync<AiUnavailableException>(()=>new AiShoppingService(new HttpClient(handler),db,Config()).AskAsync("שלום",false,default));Assert.Equal(code,error.Code);Assert.Contains("HTTP "+status,error.Message);Assert.DoesNotContain("unit-test-private-key",error.Message);Assert.DoesNotContain("sensitive question",error.Message);}
 [Fact]public async Task ConnectionProbeDoesNotRequireCatalogTables(){using var c=new SqliteConnection("Data Source=:memory:");await c.OpenAsync();await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(c).Options);var handler=new Handler(async r=>{using var body=JsonDocument.Parse(await r.Content!.ReadAsStringAsync());using var data=JsonDocument.Parse(body.RootElement.GetProperty("messages")[1].GetProperty("content").GetString()!);Assert.Empty(data.RootElement.GetProperty("catalog").EnumerateArray());return new(HttpStatusCode.OK){Content=System.Net.Http.Json.JsonContent.Create(new{choices=new[]{new{message=new{content="{\"intent\":\"greet\"}"}}}})};});await new AiShoppingService(new HttpClient(handler),db,Config()).AskAsync("שלום",false,default,connectionTest:true);}
}
