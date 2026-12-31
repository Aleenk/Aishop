using System.ComponentModel.DataAnnotations;
namespace AIShop.Models;
public class AiSettingsForm {
 [Required,RegularExpression("Gemini|OpenAICompatible")] public string Provider {get;set;}="Gemini";
 [Required,StringLength(100),RegularExpression(@"[a-zA-Z0-9_.:/-]+",ErrorMessage="שם המודל אינו תקין.")] public string Model {get;set;}="gemini-3.8-flash";
 [StringLength(500)] public string? ApiKey {get;set;}
 [StringLength(500)] public string? Endpoint {get;set;}
}
