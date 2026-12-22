using ByStemo.Scope.Core.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ByStemo.Scope.Services;

public class PdfService
{
    public string GenerateBrief(Project project, AppSettings settings)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var path = Path.Combine(Path.GetTempPath(), $"brief_{project.Id}_{DateTime.Now:yyyyMMddHHmmss}.pdf");

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Lato"));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text(settings.CompanyName).FontSize(18).Bold().FontColor(Colors.Blue.Darken2);
                        col.Item().Text("Brief di progetto").FontSize(12).FontColor(Colors.Grey.Darken1);
                    });
                    row.ConstantItem(100).AlignRight().Text(DateTime.Now.ToString("dd/MM/yyyy")).FontSize(10);
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    // Client info
                    col.Item().Text("Dati cliente").FontSize(14).Bold().FontColor(Colors.Blue.Darken2);
                    col.Item().PaddingBottom(5).LineHorizontal(1).LineColor(Colors.Blue.Lighten3);
                    col.Item().Text($"Azienda: {project.Client?.CompanyName ?? "N/D"}");
                    col.Item().Text($"Contatto: {project.Client?.ContactName ?? "N/D"}");
                    col.Item().Text($"Email: {project.Client?.Email ?? "N/D"}");
                    col.Item().Text($"Settore: {project.Client?.Sector ?? "N/D"}");
                    col.Item().PaddingBottom(10);

                    // Project info
                    col.Item().Text("Progetto").FontSize(14).Bold().FontColor(Colors.Blue.Darken2);
                    col.Item().PaddingBottom(5).LineHorizontal(1).LineColor(Colors.Blue.Lighten3);
                    col.Item().Text($"Titolo: {project.Title}");
                    col.Item().Text($"Tipo: {project.ProjectType}");
                    col.Item().Text($"Stato: {project.Status}");
                    col.Item().PaddingBottom(10);

                    // Features table
                    col.Item().Text("Feature concordate").FontSize(14).Bold().FontColor(Colors.Blue.Darken2);
                    col.Item().PaddingBottom(5).LineHorizontal(1).LineColor(Colors.Blue.Lighten3);

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Blue.Lighten4).Padding(5).Text("Feature").Bold();
                            header.Cell().Background(Colors.Blue.Lighten4).Padding(5).Text("Categoria").Bold();
                            header.Cell().Background(Colors.Blue.Lighten4).Padding(5).Text("PrioritÃ ").Bold();
                            header.Cell().Background(Colors.Blue.Lighten4).Padding(5).Text("Giorni").Bold();
                        });

                        foreach (var pf in project.ProjectFeatures)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(pf.Feature?.Name ?? "");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(pf.Feature?.Category.ToString() ?? "");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(pf.Priority.ToString());
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(pf.EffectiveDays.ToString("0.##"));
                        }
                    });
                    col.Item().PaddingBottom(10);

                    // Constraints
                    var included = project.Constraints.Where(c => c.IsIncluded).ToList();
                    if (included.Any())
                    {
                        col.Item().Text("Vincoli inclusi").FontSize(14).Bold().FontColor(Colors.Blue.Darken2);
                        col.Item().PaddingBottom(5).LineHorizontal(1).LineColor(Colors.Blue.Lighten3);
                        foreach (var c in included)
                            col.Item().Text($"â€¢ {c.ConstraintKey}" + (string.IsNullOrEmpty(c.Notes) ? "" : $" â€” {c.Notes}"));
                        col.Item().PaddingBottom(10);
                    }

                    // Exclusions
                    var excluded = project.Constraints.Where(c => !c.IsIncluded).ToList();
                    if (excluded.Any())
                    {
                        col.Item().Text("Esclusioni").FontSize(14).Bold().FontColor(Colors.Red.Darken2);
                        col.Item().PaddingBottom(5).LineHorizontal(1).LineColor(Colors.Red.Lighten3);
                        foreach (var c in excluded)
                            col.Item().Text($"â€¢ {c.ConstraintKey}");
                        col.Item().PaddingBottom(10);
                    }

                    // Estimate
                    col.Item().Text("Stima").FontSize(14).Bold().FontColor(Colors.Blue.Darken2);
                    col.Item().PaddingBottom(5).LineHorizontal(1).LineColor(Colors.Blue.Lighten3);
                    col.Item().Text($"Giorni stimati: {project.EstimatedDays ?? 0}");
                    col.Item().Text($"Costo stimato: â‚¬{(project.EstimatedCost ?? 0):N2}");
                    if (project.Discount > 0)
                        col.Item().Text($"Sconto: â‚¬{project.Discount:N2}");
                    col.Item().Text($"Totale: â‚¬{(project.FinalCost ?? project.EstimatedCost ?? 0):N2}").Bold();
                    col.Item().PaddingBottom(10);

                    // Next steps
                    col.Item().Text("Prossimi passi").FontSize(14).Bold().FontColor(Colors.Blue.Darken2);
                    col.Item().PaddingBottom(5).LineHorizontal(1).LineColor(Colors.Blue.Lighten3);
                    col.Item().Text("1. Conferma del preventivo da parte del cliente");
                    col.Item().Text("2. Definizione dettagliata dei requisiti");
                    col.Item().Text("3. Avvio della fase di progettazione");
                    col.Item().Text("4. Sviluppo e consegna secondo tempistiche concordate");
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("By Stemo â€” ").FontSize(9).FontColor(Colors.Grey.Darken1);
                    x.Span(settings.CompanyWebsite ?? "").FontSize(9).FontColor(Colors.Grey.Darken1);
                });
            });
        }).GeneratePdf(path);

        return path;
    }
}
