using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
namespace AIShop.Services;
public class AiConversationState {
 public decimal? TotalBudget {get;set;}
 public string? ProductType {get;set;}
 public string? Category {get;set;}
 public int? MinimumRamGb {get;set;}
 public string[] RequiredFeatures {get;set;}=[];
 public int? SelectedProductId {get;set;}
 public int[] BasketProductIds {get;set;}=[];
 public string? PendingQuestion {get;set;}
}
public static class AiConversationStore {
 static readonly JsonSerializerOptions Json=new(){PropertyNameCaseInsensitive=true};
 public static ISession? Session(IHttpContextAccessor? accessor){var context=accessor?.HttpContext;if(context==null)return null;var session=context.Session;var owner=context.User.FindFirstValue(ClaimTypes.NameIdentifier)??"guest";if(session.GetString("AiConversationOwner")!=owner){if(session.GetString("AiConversationOwner")!=null||owner!="guest")Clear(session);session.SetString("AiConversationOwner",owner);}return session;}
 public static List<AiConversationTurn> Read(ISession? session){try{return JsonSerializer.Deserialize<List<AiConversationTurn>>(session?.GetString("AiConversation")??"[]",Json)??[];}catch(JsonException){return [];}}
 public static AiConversationState State(ISession? session){try{return JsonSerializer.Deserialize<AiConversationState>(session?.GetString("AiConversationState")??"{}",Json)??new();}catch(JsonException){return new();}}
 public static void Save(ISession? session,List<AiConversationTurn> history,AiConversationState state){session?.SetString("AiConversation",JsonSerializer.Serialize(history.TakeLast(30)));session?.SetString("AiConversationState",JsonSerializer.Serialize(state));}
 public static void Clear(ISession session){session.Remove("AiConversation");session.Remove("AiConversationState");}
}
