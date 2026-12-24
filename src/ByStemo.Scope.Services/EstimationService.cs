using ByStemo.Scope.Core.Interfaces;
using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.Services;

public class EstimationService : IEstimationService
{
    public (int TotalDays, decimal TotalCost) Calculate(Project project, AppSettings settings)
    {
        double totalDays = 0;
        decimal totalCost = 0;

        foreach (var pf in project.PricedFeatures)
        {
            if (pf.Feature == null) continue;
            var days = pf.EffectiveDays;
            totalDays += days;
            var featureCost = (decimal)(days * 8) * settings.HourlyRate;
            totalCost += featureCost;
        }

        var multiplier = project.ProjectType switch
        {
            ProjectType.Vetrina => settings.ComplexityMultiplierSimple,
            ProjectType.ECommerce => settings.ComplexityMultiplierMedium,
            ProjectType.Gestionale => settings.ComplexityMultiplierComplex,
            ProjectType.AppMobile => settings.ComplexityMultiplierComplex,
            _ => settings.ComplexityMultiplierMedium
        };

        totalDays *= multiplier;
        totalCost *= (decimal)multiplier;

        // Fixed costs count only when the service is part of the agreement.
        if (project.Includes("hosting"))
            totalCost += settings.HostingCostAnnual + settings.DomainCost + settings.SslCost;
        if (project.Includes("maintenance"))
            totalCost += settings.MaintenanceCostYear1;

        return ((int)Math.Ceiling(totalDays), totalCost);
    }

    public decimal CalculateFeatureCost(Feature feature, AppSettings settings)
    {
        return (decimal)(feature.EstimatedDays * 8) * settings.HourlyRate;
    }
}