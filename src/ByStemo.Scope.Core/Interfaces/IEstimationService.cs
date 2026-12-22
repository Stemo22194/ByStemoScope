using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.Core.Interfaces;

public interface IEstimationService
{
    (int TotalDays, decimal TotalCost) Calculate(Project project, AppSettings settings);
    decimal CalculateFeatureCost(Feature feature, AppSettings settings);
}