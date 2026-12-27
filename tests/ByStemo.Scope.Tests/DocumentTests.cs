using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Services;

namespace ByStemo.Scope.Tests;

public class DocumentTests
{
    private static Project Sample()
    {
        var project = new Project
        {
            Id = 7, Title = "Sito Osteria del Pozzo", ProjectType = ProjectType.Vetrina, EstimatedDays = 9, EstimatedCost = 3240m, Discount = 240m, FinalCost = 3000m, PaymentMode = PaymentMode.Milestone,
            Client = new Client { CompanyName = "Osteria del Pozzo", ContactName = "Anna Verdi", Email = "anna@example.com", Phone = "055 000000", Sector = "Ristorazione" },
            QuickNotes = { new QuickNote { Text = "Foto fatte da un professionista", Kind = NoteKind.Decided }, new QuickNote { Text = "Chi traduce i testi?", Kind = NoteKind.ToClarify } },
            Pages = { new ProjectPage { Name = "Home", Notes = "Foto grande e orari subito visibili" }, new ProjectPage { Name = "Menu" } },
            Constraints = { new ProjectConstraint { ConstraintKey = "hosting", IsIncluded = true }, new ProjectConstraint { ConstraintKey = "gdpr", IsIncluded = true }, new ProjectConstraint { ConstraintKey = "training", Notes = "da valutare" } }
        };
        for (var i = 0; i < 16; i++)
            project.ProjectFeatures.Add(new ProjectFeature { FeatureId = i, Priority = (FeaturePriority)(i % 4), Feature = new Feature { Id = i, Name = $"Funzionalità di prova {i + 1}", Description = "Una descrizione breve, come nel catalogo", EstimatedDays = 1 } });
        return project;
    }

    private static AppSettings Studio() => new() { CompanyName = "By Stemo", CompanyVat = "00743110157", CompanyEmail = "info@example.com", CompanyWebsite = "example.com", VatPercent = 22, QuoteTerms = "Acconto del 30% alla conferma." };

    /// <summary>Set SCOPE_PAGES to a folder to look at the pages.</summary>
    private static void Keep(string name, List<byte[]> pages)
    {
        if (Environment.GetEnvironmentVariable("SCOPE_PAGES") is not { Length: > 0 } folder) return;
        for (var i = 0; i < pages.Count; i++) File.WriteAllBytes(Path.Combine(folder, $"{name}-{i + 1}.png"), pages[i]);
    }

    [Theory]
    [InlineData("core")] [InlineData("dynamic")] [InlineData("signature")]
    public void Every_document_can_be_made(string palette)
    {
        foreach (var kind in Enum.GetValues<DocumentKind>())
        {
            var pages = new PdfService().Pages(kind, Sample(), Studio(), DocumentModel.ByStemo(), palette);
            Assert.NotEmpty(pages);
            Keep($"{palette}-{kind}", pages);
        }
    }

    public static IEnumerable<object[]> Styles => new object[][] { new object[] { "standard" }, new object[] { "fascia" }, new object[] { "carta" } };

    private static DocumentModel Styled(string style)
    {
        var model = DocumentModel.Standard();
        if (style == "fascia") (model.Cover, model.Ink, model.Accent, model.Motto, model.TitleFont, model.TextFont, model.Logo, model.LogoWithName, model.Footer) =
            (CoverStyle.Fascia, "#2B1E22", "#8C2F45", "Siti fatti con cura", "Georgia", "Font che non esiste", Drawing(200, 100), true, "Professionista iscritto all'albo");
        if (style == "carta") (model.Cover, model.TopMargin, model.BottomMargin, model.Letterhead) = (CoverStyle.CartaIntestata, 45, 30, Drawing(595, 842));
        return model;
    }

    private static byte[] Drawing(int width, int height) => System.Text.Encoding.UTF8.GetBytes($"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {width} {height}"><rect width="{width}" height="{height}" fill="#DCE8F2"/><rect x="20" y="20" width="{width - 40}" height="{height - 100 * (height / 800) - 40}" fill="#FFFFFF"/><circle cx="50" cy="50" r="22" fill="#C0392B"/></svg>""");

    [Theory, MemberData(nameof(Styles))]
    public void Every_style_can_be_made(string style)
    {
        var studio = Studio();
        // Without a name the documents must still come out.
        studio.CompanyName = style == "standard" ? "" : "Studio Rossi";
        foreach (var kind in Enum.GetValues<DocumentKind>())
            Keep($"{style}-{kind}", new PdfService().Pages(kind, Sample(), studio, Styled(style), "core"));
    }

    [Fact]
    public void Steps_and_signature_can_be_left_out()
    {
        var (full, less) = (DocumentModel.Standard(), DocumentModel.Standard());
        (less.NextSteps, less.Signature) = (new(), false);
        foreach (var kind in new[] { DocumentKind.Brief, DocumentKind.Quote })
            Assert.NotEqual(new PdfService().Pages(kind, Sample(), Studio(), full, "core")[^1], new PdfService().Pages(kind, Sample(), Studio(), less, "core")[^1]);
    }
}
