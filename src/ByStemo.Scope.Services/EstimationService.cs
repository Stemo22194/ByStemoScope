using ByStemo.Scope.Core.Interfaces;
using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.Services;

public class EstimationService : IEstimationService
{
    public List<PriceLine> PriceLines(Project project, AppSettings settings)
    {
        var multiplier = (decimal)Multiplier(project.ProjectType, settings);
        var lines = project.PricedFeatures.Where(pf => pf.Feature != null)
            .Select(pf => new PriceLine(pf.Feature!.Name, pf.Feature.Description, (decimal)(pf.EffectiveDays * 8) * settings.HourlyRate * multiplier))
            .ToList();

        // Fixed costs count only when the service is part of the agreement.
        if (project.Includes("hosting"))
            lines.Add(new PriceLine("Hosting e dominio", "Primo anno", settings.HostingCostAnnual + settings.DomainCost + settings.SslCost));
        if (project.Includes("maintenance"))
            lines.Add(new PriceLine("Manutenzione", "Primo anno", settings.MaintenanceCostYear1));
        return lines;
    }

    public (int TotalDays, decimal TotalCost) Calculate(Project project, AppSettings settings)
    {
        var days = project.PricedFeatures.Where(pf => pf.Feature != null).Sum(pf => pf.EffectiveDays) * Multiplier(project.ProjectType, settings);
        return ((int)Math.Ceiling(days), PriceLines(project, settings).Sum(line => line.Price));
    }

    private static double Multiplier(ProjectType type, AppSettings settings) => type switch
    {
        ProjectType.Vetrina => settings.ComplexityMultiplierSimple,
        ProjectType.ECommerce => settings.ComplexityMultiplierMedium,
        ProjectType.Gestionale => settings.ComplexityMultiplierComplex,
        ProjectType.AppMobile => settings.ComplexityMultiplierComplex,
        _ => settings.ComplexityMultiplierMedium
    };

    public decimal CalculateFeatureCost(Feature feature, AppSettings settings)
    {
        return (decimal)(feature.EstimatedDays * 8) * settings.HourlyRate;
    }
}