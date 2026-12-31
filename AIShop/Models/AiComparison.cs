namespace AIShop.Models;
public record AiComparisonRow(string Label,string Left,string Right,bool IsDifferent,bool IsMissing);
public record AiComparison(int LeftId,int RightId,string LeftName,string RightName,decimal PriceDifference,IReadOnlyList<AiComparisonRow> Rows,IReadOnlyList<string> MissingFields);
