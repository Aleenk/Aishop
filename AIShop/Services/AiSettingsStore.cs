using System.Security.Cryptography;
using System.Text.Json;
using AIShop.Models;
using Microsoft.AspNetCore.DataProtection;
namespace AIShop.Services;
// The key is protected at rest and never returned to the browser.
public class AiSettingsStore(IConfiguration configuration,IDataProtectionProvider protection) {
 readonly IDataProtector protector=protection.CreateProtector("AIShop.AiSettings.v1");
 string SettingsPath=>configuration["AI:SettingsPath"]??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AIShop","assistant.protected");
 Dictionary<string,string?> Read() {
  try{return File.Exists(SettingsPath)?JsonSerializer.Deserialize<Dictionary<string,string?>>(protector.Unprotect(File.ReadAllText(SettingsPath)))??new():new();}
  catch(Exception e) when(e is IOException or UnauthorizedAccessException or CryptographicException or JsonException){return new();}
 }
 public IConfiguration Snapshot() {
  var saved=Read();return new ConfigurationBuilder().AddConfiguration(configuration).AddInMemoryCollection(saved).Build();
 }
 public bool HasKey=>!string.IsNullOrWhiteSpace(Snapshot()["AI:ApiKey"]);
 public bool IsConfigured=>Snapshot()["AI:Provider"]=="OpenAICompatible" ? !string.IsNullOrWhiteSpace(Snapshot()["AI:Endpoint"]) : HasKey;
 public AiSettingsForm PublicForm(){var c=Snapshot();return new(){Provider=c["AI:Provider"]??"Gemini",Model=c["AI:Model"]??"gemini-3.8-flash",Endpoint=c["AI:Endpoint"]};}
 public async Task SaveAsync(AiSettingsForm form) {
  var old=Snapshot();var key=string.IsNullOrWhiteSpace(form.ApiKey)?(old["AI:Provider"]??"Gemini")==form.Provider?old["AI:ApiKey"]:null:form.ApiKey.Trim();
  if(key?.Any(char.IsWhiteSpace)==true)throw new ShopException("המפתח מכיל רווחים או שורות חדשות. העתיקי רק את המפתח עצמו.");
  if(form.Provider=="Gemini" && string.IsNullOrWhiteSpace(key))throw new ShopException("יש להזין מפתח Gemini במסך זה. אין לשלוח אותו בצ׳אט.");
  if(form.Provider=="OpenAICompatible" && (!Uri.TryCreate(form.Endpoint,UriKind.Absolute,out var uri) || !string.IsNullOrEmpty(uri.UserInfo) || (uri.Scheme!="https" && !(uri.Scheme=="http" && uri.IsLoopback))))throw new ShopException("לשירות מרוחק יש להגדיר כתובת HTTPS; שירות מקומי יכול להשתמש ב־http://localhost.");
  var data=new Dictionary<string,string?>{{"AI:Provider",form.Provider},{"AI:Model",form.Model.Trim()},{"AI:Endpoint",form.Provider=="OpenAICompatible"?form.Endpoint?.Trim():null},{"AI:ApiKey",key}};
  Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
  var temporary=SettingsPath+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{await File.WriteAllTextAsync(temporary,protector.Protect(JsonSerializer.Serialize(data)));File.Move(temporary,SettingsPath,true);}
  catch(Exception e) when(e is IOException or UnauthorizedAccessException){throw new ShopException("לא ניתן לשמור הגדרות במחשב. בדקי הרשאת כתיבה לתיקיית המשתמש.");}
  finally{if(File.Exists(temporary))File.Delete(temporary);}
 }
}
