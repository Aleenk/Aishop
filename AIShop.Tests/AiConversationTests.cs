using System.Text.Json;
using AIShop.Data;
using AIShop.Models;
using AIShop.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;
namespace AIShop.Tests;
public class AiConversationTests
{
 sealed class Session : ISession {
  readonly Dictionary<string,byte[]> values=new();public bool IsAvailable=>true;public string Id=>"unit";public IEnumerable<string> Keys=>values.Keys;
  public void Clear()=>values.Clear();public Task CommitAsync(CancellationToken c=default)=>Task.CompletedTask;public Task LoadAsync(CancellationToken c=default)=>Task.CompletedTask;public void Remove(string key)=>values.Remove(key);public void Set(string key,byte[] value)=>values[key]=value;public bool TryGetValue(string key,out byte[] value)=>values.TryGetValue(key,out value!);
 }
 sealed class Handler(Func<HttpRequestMessage,Task<HttpResponseMessage>> send):HttpMessageHandler{protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken c)=>send(r);}
 [Fact]public async Task ConfiguredProviderReceivesKeyAndConversationAndClarifiesBudget(){
  using var connection=new SqliteConnection("Data Source=:memory:");await connection.OpenAsync();await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options);await db.Database.EnsureCreatedAsync();
  var category=new Category{Name="מחשבים ניידים"};db.Categories.Add(category);await db.SaveChangesAsync();var product=new Product{Name="מחשב ללימודים",Description="לימודים ועבודה",Specifications="RAM: 16GB; SSD: 512GB",Price=3000,StockQuantity=4,CategoryId=category.Id,ImageUrl="/images/product-placeholder.svg"};db.Products.Add(product);await db.SaveChangesAsync();
  var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".protected");try{
   var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"AI:SettingsPath",path}}).Build();var settings=new AiSettingsStore(config,new EphemeralDataProtectionProvider());await settings.SaveAsync(new(){Provider="Gemini",Model="test-model",ApiKey="encrypted-server-key"});
   int calls=0;var handler=new Handler(async request=>{
    Assert.Equal("encrypted-server-key",request.Headers.GetValues("x-goog-api-key").Single());using var body=JsonDocument.Parse(await request.Content!.ReadAsStringAsync());using var data=JsonDocument.Parse(body.RootElement.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString()!);
    if(calls==1){var history=data.RootElement.GetProperty("conversation");Assert.Equal(1,history.GetArrayLength());Assert.Equal("אני רוצה מחשב להנדסת תוכנה",history[0].GetProperty("Question").GetString());}
    object selection=calls++==0?new{intent="clarify",clarification="budget",useCase="engineering"}:new{intent="recommend",productIds=new[]{product.Id},maxBudget=4000,category=category.Name,requiredFeatures=new[]{"16GB"},useCase="engineering"};
    return new(System.Net.HttpStatusCode.OK){Content=System.Net.Http.Json.JsonContent.Create(new{candidates=new[]{new{content=new{parts=new[]{new{text=JsonSerializer.Serialize(selection)}}}}}})};
   });
   var context=new DefaultHttpContext{Session=new Session()};var service=new AiShoppingService(new HttpClient(handler),db,config,new HttpContextAccessor{HttpContext=context},settings);
   var first=await service.AskAsync("אני רוצה מחשב להנדסת תוכנה",false,default);Assert.Contains("תקציב",first.Message);Assert.Empty(first.Products);
   var second=await service.AskAsync("עד 4000 שקל",false,default);Assert.Equal(3000,Assert.Single(second.Products).Price);Assert.Equal(2,calls);
  }finally{File.Delete(path);}
 }
 [Fact]public async Task QuotaErrorHasActionableCode(){using var conn=new SqliteConnection("Data Source=:memory:");await conn.OpenAsync();await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn).Options);await db.Database.EnsureCreatedAsync();var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"AI:ApiKey","unit-test-key"}}).Build();var service=new AiShoppingService(new HttpClient(new Handler(_=>Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.TooManyRequests)))),db,config);var error=await Assert.ThrowsAsync<AiUnavailableException>(()=>service.AskAsync("שלום",false,default));Assert.Equal("quota",error.Code);Assert.Empty(await db.Orders.ToListAsync());}
}
