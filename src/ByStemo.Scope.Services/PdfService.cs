using System.Globalization;
using ByStemo.Scope.Core.Models;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ByStemo.Scope.Services;

public class PdfService
{
    private const string Display = "Manrope";
    private const string Body = "Inter";
    private const float Side = 42;

    private static readonly CultureInfo Italian = CultureInfo.GetCultureInfo("it-IT");

    /// <summary>The three identities of the By Stemo design system.</summary>
    private sealed record Palette(string Primary, string Background, string Accent, string AccentSoft, string Secondary, string Muted, string Border);

    private static Palette PaletteFor(string identity) => identity switch
    {
        "dynamic" => new("#151515", "#F5F5F2", "#B8D96B", "#F1F6E3", "#858585", "#55564F", "#DADAD2"),
        "signature" => new("#171D2A", "#F2F0EA", "#C58B63", "#F6EAE1", "#858D9C", "#5B6170", "#DDD7CA"),
        _ => new("#17191E", "#F4F4F1", "#4778E8", "#E9EEFD", "#858A96", "#5E6270", "#DCDCD6")
    };

    static PdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;

        // The brand fonts travel with the app: the PC may not have them.
        var assembly = typeof(PdfService).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("Fonts.")))
        {
            var isDisplay = name.Contains(Display);
            Register(isDisplay ? Display : Body);

            // QuestPDF always ends its fallback list with Lato, which it reads from a file next to the
            // executable. The app is a single file, so Inter answers to that name as well.
            if (!isDisplay)
                Register("Lato");

            void Register(string family)
            {
                using var font = assembly.GetManifestResourceStream(name)!;
                FontManager.RegisterFontWithCustomName(family, font);
            }
        }
    }

    /// <summary>Writes the document as PDF. The version is part of the quote number.</summary>
    public void Generate(DocumentKind kind, Project project, AppSettings settings, string identity, string path, int version = 1)
    {
        var c = PaletteFor(identity);
        var (title, content) = kind switch
        {
            DocumentKind.Quote => ("Preventivo", (Action<ColumnDescriptor>)(column => QuoteContent(column, project, settings, version, c))),
            DocumentKind.Recap => ("Riepilogo dell'incontro", column => RecapContent(column, project, c)),
            _ => ("Brief di progetto", column => BriefContent(column, project, c))
        };

        Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.PageColor(c.Background);
            page.DefaultTextStyle(x => x.FontFamily(Body).FontSize(9.5f).FontColor(c.Primary).LineHeight(1.4f));

            page.Header().Column(header =>
            {
                header.Item().ShowOnce().Element(e => Cover(e, title, project, settings, c));
                header.Item().SkipOnce().Element(e => RunningHeader(e, project, settings, c));
            });
            page.Content().PaddingHorizontal(Side).PaddingTop(18).PaddingBottom(4).Column(column =>
            {
                column.Spacing(17);
                content(column);
            });
            page.Footer().PaddingHorizontal(Side).PaddingBottom(22).Element(e => Footer(e, settings, c));
        }))
        .WithMetadata(new DocumentMetadata
        {
            Title = $"{title}: {project.Title}",
            Author = settings.CompanyName,
            Language = "it-IT"
        })
        .GeneratePdf(path);
    }

    private static void BriefContent(ColumnDescriptor column, Project project, Palette c)
    {
        column.Item().Element(e => Summary(e, project, c));
        column.Item().Element(e => Features(e, project, c));
        if (project.Constraints.Count > 0)
            column.Item().ShowEntire().Element(e => Constraints(e, project, c));
        column.Item().ShowEntire().Element(e => NextSteps(e, c));
    }

    // ---- Quote

    private static void QuoteContent(ColumnDescriptor column, Project project, AppSettings settings, int version, Palette c)
    {
        var lines = Rounded(new EstimationService().PriceLines(project, settings));
        var gross = lines.Sum(line => line.Price);
        var net = Math.Max(0m, gross - project.Discount);
        var vat = Math.Round(net * settings.VatPercent / 100m, 2, MidpointRounding.AwayFromZero);
        var expiry = DateTime.Today.AddDays(settings.QuoteValidityDays);

        column.Item().Row(row =>
        {
            row.Spacing(14);
            row.RelativeItem(3).Element(e => InfoCard(e, c,
                ("Numero", $"{project.Id}/{version}"),
                ("Data", DateTime.Today.ToString("d MMMM yyyy", Italian)),
                ("Cliente", project.Client?.CompanyName ?? "Non indicato"),
                ("Referente", project.Client?.ContactName),
                ("Email", project.Client?.Email),
                ("Telefono", project.Client?.Phone)));
            row.RelativeItem(2).Background(c.Primary).CornerRadius(12).Padding(18).Column(total =>
            {
                total.Item().Text(vat > 0 ? "Totale IVA inclusa" : "Totale").FontColor("#C9CBD1");
                total.Item().Text(Money(net + vat)).FontFamily(Display).ExtraBold().FontSize(23).LineHeight(1.3f).FontColor(Colors.White);
                total.Item().PaddingTop(8).Text($"Valido fino al {expiry.ToString("d MMMM yyyy", Italian)}").FontColor(Colors.White);
            });
        });

        column.Item().Column(items =>
        {
            items.Item().EnsureSpace(110).Element(e => Heading(e, "Voci del preventivo"));
            items.Item().Table(table =>
            {
                table.ColumnsDefinition(columns => { columns.RelativeColumn(); columns.ConstantColumn(100); });
                table.Header(header =>
                {
                    IContainer Head(IContainer cell) => cell.BorderBottom(1).BorderColor(c.Primary).PaddingBottom(6)
                        .DefaultTextStyle(x => x.FontSize(8.5f).SemiBold().FontColor(c.Muted));
                    header.Cell().Element(Head).Text("Voce");
                    header.Cell().Element(Head).AlignRight().Text("Importo");
                });
                IContainer Row(IContainer cell) => cell.BorderBottom(0.75f).BorderColor(c.Border).PaddingVertical(7);
                foreach (var line in lines)
                {
                    table.Cell().Element(Row).PaddingRight(14).ShowEntire().Column(name =>
                    {
                        name.Item().Text(line.Name).SemiBold();
                        if (!string.IsNullOrWhiteSpace(line.Description))
                            name.Item().Text(line.Description).FontSize(8.5f).FontColor(c.Muted);
                    });
                    table.Cell().Element(Row).AlignRight().Text(line.Price == 0 ? "Incluso" : Money(line.Price)).SemiBold();
                }
            });

            items.Item().ShowEntire().PaddingTop(12).AlignRight().Width(230).Column(totals =>
            {
                void Total(string label, decimal amount) => totals.Item().PaddingVertical(2.5f).Row(row =>
                {
                    row.RelativeItem().Text(label).FontColor(c.Muted);
                    row.AutoItem().Text(Money(amount)).SemiBold();
                });
                if (project.Discount > 0)
                {
                    Total("Subtotale", gross);
                    Total("Sconto", net - gross);
                }
                if (vat > 0)
                {
                    Total("Imponibile", net);
                    Total($"IVA {settings.VatPercent.ToString("0.##", Italian)}%", vat);
                }
                totals.Item().PaddingTop(5).BorderTop(1).BorderColor(c.Primary).PaddingTop(7).Row(row =>
                {
                    row.RelativeItem().AlignMiddle().Text("Totale").FontFamily(Display).ExtraBold().FontSize(12);
                    row.AutoItem().Text(Money(net + vat)).FontFamily(Display).ExtraBold().FontSize(15);
                });
            });
        });

        var later = project.ProjectFeatures.Where(pf => pf.Priority == FeaturePriority.Wont).Select(pf => pf.Feature?.Name).ToList();
        if (later.Count > 0)
            column.Item().ShowEntire().Column(item =>
            {
                item.Item().Element(e => Heading(e, "Non compreso, rimandato a dopo"));
                item.Item().Text(string.Join(" · ", later)).FontColor(c.Muted);
            });
        if (project.Constraints.Count > 0)
            column.Item().ShowEntire().Element(e => Constraints(e, project, c));

        var terms = new[]
        {
            $"Preventivo valido {(settings.QuoteValidityDays == 1 ? "1 giorno" : $"{settings.QuoteValidityDays} giorni")}, fino al {expiry.ToString("d MMMM yyyy", Italian)}.",
            project.EstimatedDays > 0 ? $"Tempo di lavoro stimato: {(project.EstimatedDays == 1 ? "1 giorno" : $"{project.EstimatedDays} giorni")}." : null,
            project.PaymentMode == null ? null : $"Pagamento: {Labels.For(project.PaymentMode).ToLower(Italian)}.",
            vat > 0 ? null : "Importi al netto di IVA, se dovuta.",
            settings.QuoteTerms?.Trim()
        };
        column.Item().Column(item =>
        {
            item.Item().EnsureSpace(80).Element(e => Heading(e, "Condizioni"));
            foreach (var term in terms.Where(term => !string.IsNullOrWhiteSpace(term)))
                item.Item().PaddingBottom(3).Text(term);
        });
        column.Item().ShowEntire().Element(e => Card(e, c)).Column(item =>
        {
            item.Item().Text("Per accettazione").FontFamily(Display).Bold().FontSize(11.5f);
            item.Item().PaddingTop(34).Row(row =>
            {
                row.Spacing(24);
                row.RelativeItem(2).BorderTop(0.75f).BorderColor(c.Secondary).PaddingTop(5).Text("Data").FontSize(8.5f).FontColor(c.Muted);
                row.RelativeItem(4).BorderTop(0.75f).BorderColor(c.Secondary).PaddingTop(5).Text("Firma del cliente").FontSize(8.5f).FontColor(c.Muted);
            });
        });
    }

    // Amounts are printed to the cent: the largest line takes the difference, so the column adds up.
    private static List<PriceLine> Rounded(List<PriceLine> lines)
    {
        static decimal Cents(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
        var rounded = lines.Select(line => line with { Price = Cents(line.Price) }).ToList();
        var difference = Cents(lines.Sum(line => line.Price)) - rounded.Sum(line => line.Price);
        if (difference != 0)
        {
            var largest = rounded.IndexOf(rounded.MaxBy(line => line.Price)!);
            rounded[largest] = rounded[largest] with { Price = rounded[largest].Price + difference };
        }
        return rounded;
    }

    // ---- Recap

    private static void RecapContent(ColumnDescriptor column, Project project, Palette c)
    {
        var sections = PlanSummary.ForClient(project);
        if (sections.Count == 0)
            column.Item().Text("Ancora nulla da riepilogare.").FontColor(c.Muted);
        foreach (var section in sections)
            column.Item().Column(item =>
            {
                item.Item().EnsureSpace(70).Element(e => Heading(e, section.Title));
                foreach (var line in section.Lines)
                    item.Item().ShowEntire().BorderTop(0.75f).BorderColor(c.Border).PaddingVertical(6).Column(text =>
                    {
                        text.Item().Text(line.Name).SemiBold();
                        if (line.Text.Length > 0)
                            text.Item().Text(line.Text).FontSize(8.5f).FontColor(c.Muted);
                    });
            });
    }

    private static void Cover(IContainer container, string title, Project project, AppSettings settings, Palette c)
    {
        container.Background(c.Primary).Layers(layers =>
        {
            // Diagonal bands of the design system, kept to the right so the title stays clear.
            layers.Layer().AlignRight().Width(230).Svg(size => FormattableString.Invariant($"""
                <svg xmlns="http://www.w3.org/2000/svg" width="{size.Width}" height="{size.Height}" viewBox="0 0 {size.Width} {size.Height}">
                <g transform="translate({size.Width - 230} {size.Height - 200})">
                <path d="M210 -60 H262 L2 200 H-50 Z" fill="{c.Secondary}" fill-opacity="0.24"/>
                <path d="M282 -60 H372 L112 200 H22 Z" fill="{c.Accent}"/>
                </g></svg>
                """));

            layers.PrimaryLayer().PaddingHorizontal(Side).PaddingTop(30).PaddingBottom(24).Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.ConstantItem(42).Height(37.5f).Svg(Monogram(c.Accent, "#FFFFFF")).FitArea();
                    row.RelativeItem().PaddingLeft(10).AlignMiddle().Column(brand =>
                    {
                        brand.Item().Text(settings.CompanyName.ToUpper(Italian)).FontFamily(Display).ExtraBold().FontSize(14).LineHeight(1.15f).FontColor(Colors.White);
                        brand.Item().Text("La tecnologia, resa utile.").FontSize(8.5f).FontColor("#C9CBD1");
                    });
                });
                column.Item().PaddingTop(26).Text(title).SemiBold().FontSize(10).FontColor(c.Accent);
                column.Item().PaddingTop(4).PaddingRight(150).Text(project.Title).FontFamily(Display).ExtraBold().FontSize(25).LineHeight(1.15f).FontColor(Colors.White);
                column.Item().PaddingTop(7).PaddingRight(150).Text($"{project.Client?.CompanyName ?? "Cliente non indicato"} · {DateTime.Now.ToString("d MMMM yyyy", Italian)}").FontSize(10).FontColor("#C9CBD1");
            });
        });
    }

    private static void RunningHeader(IContainer container, Project project, AppSettings settings, Palette c)
    {
        container.PaddingHorizontal(Side).PaddingTop(24).BorderBottom(0.75f).BorderColor(c.Border).PaddingBottom(9).Row(row =>
        {
            row.ConstantItem(20).Height(17.9f).Svg(Monogram(c.Accent, c.Primary)).FitArea();
            row.ConstantItem(150).PaddingLeft(7).AlignMiddle().Text(settings.CompanyName.ToUpper(Italian)).FontFamily(Display).ExtraBold().FontSize(9);
            row.RelativeItem().AlignMiddle().AlignRight().Text(project.Title).FontSize(8.5f).FontColor(c.Muted).ClampLines(1);
        });
    }

    private static void Summary(IContainer container, Project project, Palette c)
    {
        container.Row(row =>
        {
            row.Spacing(14);
            row.RelativeItem(3).Element(e => InfoCard(e, c,
                ("Cliente", project.Client?.CompanyName ?? "Non indicato"),
                ("Referente", project.Client?.ContactName),
                ("Email", project.Client?.Email),
                ("Telefono", project.Client?.Phone),
                ("Settore", project.Client?.Sector),
                ("Tipo", Labels.For(project.ProjectType)),
                ("Stato", Labels.For(project.Status)),
                ("Pagamento", project.PaymentMode == null ? null : Labels.For(project.PaymentMode))));

            row.RelativeItem(2).Background(c.Primary).CornerRadius(12).Padding(18).Column(column =>
            {
                var estimate = project.EstimatedCost ?? 0;
                column.Item().Text("Totale stimato").FontColor("#C9CBD1");
                column.Item().Text(Money(project.FinalCost ?? estimate)).FontFamily(Display).ExtraBold().FontSize(23).LineHeight(1.3f).FontColor(Colors.White);
                if (project.Discount > 0)
                    column.Item().Text($"{Money(estimate)} meno sconto di {Money(project.Discount)}").FontSize(8.5f).FontColor("#C9CBD1");
                column.Item().PaddingTop(8).Text(text =>
                {
                    text.DefaultTextStyle(x => x.FontColor(Colors.White));
                    text.Span($"{project.EstimatedDays ?? 0}").SemiBold().FontColor(c.Accent);
                    text.Span(project.EstimatedDays == 1 ? " giorno di lavoro" : " giorni di lavoro");
                });
                column.Item().Text(text =>
                {
                    text.DefaultTextStyle(x => x.FontColor(Colors.White));
                    text.Span($"{project.PricedFeatures.Count()}").SemiBold().FontColor(c.Accent);
                    text.Span(" funzionalità");
                });
            });
        });
    }

    private static void InfoCard(IContainer container, Palette c, params (string Label, string? Value)[] lines)
        => Card(container, c).Table(table =>
        {
            table.ColumnsDefinition(columns => { columns.ConstantColumn(66); columns.RelativeColumn(); });
            foreach (var (label, value) in lines.Where(line => !string.IsNullOrWhiteSpace(line.Value)))
            {
                table.Cell().PaddingVertical(2.5f).Text(label).FontColor(c.Muted);
                table.Cell().PaddingVertical(2.5f).Text(value!).SemiBold();
            }
        });

    private static void Features(IContainer container, Project project, Palette c)
    {
        container.Column(column =>
        {
            column.Item().EnsureSpace(110).Element(e => Heading(e, "Funzionalità concordate"));
            if (project.ProjectFeatures.Count == 0)
            {
                column.Item().Text("Nessuna funzionalità selezionata.").FontColor(c.Muted);
                return;
            }

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn();
                    columns.ConstantColumn(78);
                    columns.ConstantColumn(82);
                    columns.ConstantColumn(44);
                });
                table.Header(header =>
                {
                    IContainer Head(IContainer cell) => cell.BorderBottom(1).BorderColor(c.Primary).PaddingBottom(6)
                        .DefaultTextStyle(x => x.FontSize(8.5f).SemiBold().FontColor(c.Muted));
                    header.Cell().Element(Head).Text("Funzionalità");
                    header.Cell().Element(Head).Text("Categoria");
                    header.Cell().Element(Head).Text("Priorità");
                    header.Cell().Element(Head).AlignRight().Text("Giorni");
                });

                IContainer Row(IContainer cell) => cell.BorderBottom(0.75f).BorderColor(c.Border).PaddingVertical(7);
                foreach (var pf in project.ProjectFeatures.OrderBy(pf => pf.Priority))
                {
                    table.Cell().Element(Row).PaddingRight(14).ShowEntire().Column(name =>
                    {
                        name.Item().Text(pf.Feature?.Name ?? $"Funzionalità {pf.FeatureId}").SemiBold();
                        if (!string.IsNullOrWhiteSpace(pf.Feature?.Description))
                            name.Item().Text(pf.Feature.Description).FontSize(8.5f).FontColor(c.Muted);
                    });
                    table.Cell().Element(Row).Text(pf.Feature == null ? "" : Labels.For(pf.Feature.Category)).FontColor(c.Muted);
                    table.Cell().Element(Row).Text(Labels.For(pf.Priority));
                    table.Cell().Element(Row).AlignRight().Text(pf.Priority == FeaturePriority.Wont ? "–" : pf.EffectiveDays.ToString("0.##", Italian)).SemiBold();
                }
            });

            // Explain the difference, or the client will add up the column and find another number.
            if (Math.Abs(project.PricedFeatures.Sum(pf => pf.EffectiveDays) - (project.EstimatedDays ?? 0)) > 0.001)
                column.Item().PaddingTop(8).Text("I giorni totali tengono conto della complessità del progetto e sono arrotondati al giorno intero.")
                    .FontSize(8.5f).FontColor(c.Muted);
        });
    }

    private static void Constraints(IContainer container, Project project, Palette c)
    {
        void List(IContainer cell, string title, bool included) => cell.Element(e => Card(e, c)).Column(column =>
        {
            column.Item().PaddingBottom(6).Text(title).FontFamily(Display).Bold().FontSize(11.5f);
            var items = project.Constraints.Where(x => x.IsIncluded == included).ToList();
            if (items.Count == 0)
                column.Item().Text(included ? "Nessun servizio aggiuntivo." : "Nessuna esclusione.").FontColor(c.Muted);
            foreach (var item in items)
                column.Item().PaddingVertical(2).Row(row =>
                {
                    row.ConstantItem(16).PaddingTop(3).Width(8).Height(8).Svg(included ? Check(c.Primary) : Dash(c.Secondary)).FitArea();
                    var label = Labels.ForConstraint(item.ConstraintKey) + (string.IsNullOrWhiteSpace(item.Notes) ? "" : $": {item.Notes}");
                    row.RelativeItem().Text(label).FontColor(included ? c.Primary : c.Muted);
                });
        });

        container.Row(row =>
        {
            row.Spacing(14);
            row.RelativeItem().Element(e => List(e, "Incluso", true));
            row.RelativeItem().Element(e => List(e, "Non incluso", false));
        });
    }

    private static void NextSteps(IContainer container, Palette c)
    {
        string[] steps =
        {
            "Conferma del preventivo da parte del cliente",
            "Definizione dettagliata dei requisiti",
            "Avvio della fase di progettazione",
            "Sviluppo e consegna nei tempi concordati"
        };
        container.Column(column =>
        {
            column.Item().Element(e => Heading(e, "Prossimi passi"));
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns => { columns.RelativeColumn(); columns.RelativeColumn(); });
                for (var i = 0; i < steps.Length; i++)
                {
                    var step = i;
                    // Read down the first column, then the second.
                    table.Cell().Row((uint)(step % 2 + 1)).Column((uint)(step / 2 + 1)).PaddingBottom(6).PaddingRight(12).Row(row =>
                    {
                        row.ConstantItem(20).Height(20).Background(c.AccentSoft).CornerRadius(10).AlignCenter().AlignMiddle()
                            .Text($"{step + 1}").FontFamily(Display).Bold().FontSize(9).LineHeight(1);
                        row.RelativeItem().PaddingLeft(9).AlignMiddle().Text(steps[step]);
                    });
                }
            });
        });
    }

    private static void Footer(IContainer container, AppSettings settings, Palette c)
    {
        var contacts = new[]
        {
            settings.CompanyName, settings.CompanyAddress,
            string.IsNullOrWhiteSpace(settings.CompanyVat) ? null : $"P. IVA {settings.CompanyVat}",
            settings.CompanyEmail, settings.CompanyPhone, settings.CompanyWebsite
        };
        container.BorderTop(0.75f).BorderColor(c.Border).PaddingTop(8).DefaultTextStyle(x => x.FontSize(8).FontColor(c.Muted)).Row(row =>
        {
            row.RelativeItem().Text(string.Join(" · ", contacts.Where(x => !string.IsNullOrWhiteSpace(x))));
            row.ConstantItem(70).AlignRight().Text(text =>
            {
                text.Span("Pagina ");
                text.CurrentPageNumber();
                text.Span(" di ");
                text.TotalPages();
            });
        });
    }

    private static void Heading(IContainer container, string text)
        => container.PaddingBottom(9).Text(text).FontFamily(Display).ExtraBold().FontSize(14);

    private static IContainer Card(IContainer container, Palette c)
        => container.Background(Colors.White).Border(0.75f).BorderColor(c.Border).CornerRadius(12).Padding(16);

    private static string Money(decimal value) => (value < 0 ? "-€" : "€") + Math.Abs(value).ToString("N2", Italian);

    private static string Monogram(string accent, string primary) => $"""
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 140 125"><g fill-rule="evenodd">
        <path d="M49 53L67 73L91 74L97 78L96 87L79 109L99 109L121 81L121 68L116 61L110 58L85 53Z M30 32L38 42L47 38L58 38L68 40L112 40L99 23L92 19L43 19L39 20Z" fill="{accent}"/>
        <path d="M22 43L13 56L12 63L14 69L51 108L69 109L76 100L61 89L26 51Z" fill="{primary}"/></g></svg>
        """;

    private static string Check(string color)
        => $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 16"><path d="M2 8.5L6.2 12.5L14 4" fill="none" stroke="{color}" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"/></svg>""";

    private static string Dash(string color)
        => $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 16"><path d="M3 8H13" fill="none" stroke="{color}" stroke-width="2.4" stroke-linecap="round"/></svg>""";
}
