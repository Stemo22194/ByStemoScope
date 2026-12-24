using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.Core.Interfaces;

public interface IEstimationService
{
    /// <summary>Every item that makes up the price; their sum is the total before discount.</summary>
    List<PriceLine> PriceLines(Project project, AppSettings settings);
    (int TotalDays, decimal TotalCost) Calculate(Project project, AppSettings settings);
    decimal CalculateFeatureCost(Feature feature, AppSettings settings);
}