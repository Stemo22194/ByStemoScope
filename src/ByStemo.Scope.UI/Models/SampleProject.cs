using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.UI.Models;

/// <summary>An invented consultation, for the preview of the models.</summary>
public static class SampleProject
{
    public static Project Create()
    {
        ProjectFeature Item(int id, string name, string text, FeatureCategory category, FeaturePriority priority, double days) => new()
        {
            FeatureId = id, Priority = priority, Feature = new Feature { Id = id, Name = name, Description = text, Category = category, EstimatedDays = days }
        };
        return new Project
        {
            Id = 1, Title = "Nuovo sito", ProjectType = ProjectType.Vetrina, Status = ProjectStatus.Proposed, PaymentMode = PaymentMode.Milestone,
            EstimatedDays = 6, EstimatedCost = 2160m, FinalCost = 2160m,
            Client = new Client { CompanyName = "Cliente di esempio", ContactName = "Nome Cognome", Email = "cliente@example.com", Sector = "Ristorazione" },
            ProjectFeatures =
            {
                Item(1, "Pagina iniziale", "Presentazione, orari e contatti", FeatureCategory.Design, FeaturePriority.Must, 2),
                Item(2, "Modulo di contatto", "Richieste inviate per email", FeatureCategory.Frontend, FeaturePriority.Must, 1),
                Item(3, "Galleria", "Foto del locale e dei piatti", FeatureCategory.Contenuti, FeaturePriority.Should, 3),
                Item(4, "Prenotazioni online", "Da valutare dopo il lancio", FeatureCategory.Backend, FeaturePriority.Wont, 4)
            },
            Constraints = { new ProjectConstraint { ConstraintKey = "gdpr", IsIncluded = true }, new ProjectConstraint { ConstraintKey = "training" } },
            Pages = { new ProjectPage { Name = "Home", Notes = "Foto grande e orari subito visibili" }, new ProjectPage { Name = "Contatti" } },
            QuickNotes = { new QuickNote { Text = "Le foto le fornisce il cliente", Kind = NoteKind.Decided }, new QuickNote { Text = "Serve la versione inglese?", Kind = NoteKind.ToClarify } }
        };
    }
}
