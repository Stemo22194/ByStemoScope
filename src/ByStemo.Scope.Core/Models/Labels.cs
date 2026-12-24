namespace ByStemo.Scope.Core.Models;

/// <summary>Italian names shown in the app and in the documents.</summary>
public static class Labels
{
    public static string For(ProjectType type) => type switch
    {
        ProjectType.Vetrina => "Sito vetrina",
        ProjectType.ECommerce => "E-commerce",
        ProjectType.Gestionale => "Gestionale",
        ProjectType.AppMobile => "App mobile",
        ProjectType.IntegrazioneApi => "Integrazione API",
        ProjectType.Custom => "Su misura",
        _ => type.ToString()
    };

    public static string For(ProjectStatus status) => status switch
    {
        ProjectStatus.Draft => "Bozza",
        ProjectStatus.Proposed => "Proposta",
        ProjectStatus.Accepted => "Accettata",
        ProjectStatus.InProgress => "In corso",
        ProjectStatus.Completed => "Completata",
        ProjectStatus.Rejected => "Rifiutata",
        _ => status.ToString()
    };

    /// <summary>MoSCoW priorities worded for a client.</summary>
    public static string For(FeaturePriority priority) => priority switch
    {
        FeaturePriority.Must => "Essenziale",
        FeaturePriority.Should => "Importante",
        FeaturePriority.Could => "Opzionale",
        FeaturePriority.Wont => "Rimandata",
        _ => priority.ToString()
    };

    public static string For(PaymentMode? mode) => mode switch
    {
        PaymentMode.Upfront => "Anticipato",
        PaymentMode.Milestone => "A tappe",
        PaymentMode.Installments => "A rate",
        _ => "Da definire"
    };

    public static string For(DocumentKind kind) => kind switch
    {
        DocumentKind.Quote => "Preventivo",
        DocumentKind.Recap => "Riepilogo",
        _ => "Brief"
    };

    public static string For(FeatureCategory category)
        => category == FeatureCategory.Seo ? "SEO" : category.ToString();

    public static string ForConstraint(string key) => key switch
    {
        "gdpr" => "Protezione dati (GDPR)",
        "accessibility" => "Accessibilità",
        "hosting" => "Hosting",
        "maintenance" => "Manutenzione",
        "training" => "Formazione",
        "migration" => "Migrazione dati",
        "seo" => "SEO",
        "performance" => "Prestazioni",
        _ => key
    };
}
