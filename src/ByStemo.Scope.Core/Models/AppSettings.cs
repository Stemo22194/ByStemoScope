namespace ByStemo.Scope.Core.Models;

public class AppSettings
{
    // Company
    public string CompanyName { get; set; } = "";
    public string? CompanyLogoPath { get; set; }
    public string? CompanyEmail { get; set; }
    public string? CompanyPhone { get; set; }
    public string? CompanyVat { get; set; }
    public string? CompanyAddress { get; set; }
    public string? CompanyWebsite { get; set; }

    // Pricing
    public decimal HourlyRate { get; set; } = 45m;
    public double ComplexityMultiplierSimple { get; set; } = 1.0;
    public double ComplexityMultiplierMedium { get; set; } = 1.2;
    public double ComplexityMultiplierComplex { get; set; } = 1.5;
    public decimal MinimumMarginPercent { get; set; } = 30m;
    public decimal MaxDiscountPercent { get; set; } = 15m;
    public decimal HostingCostAnnual { get; set; } = 120m;
    public decimal DomainCost { get; set; } = 15m;
    public decimal SslCost { get; set; } = 0m;
    public decimal MaintenanceCostYear1 { get; set; } = 300m;

    // Documents
    /// <summary>0 when VAT is not added to the quote.</summary>
    public decimal VatPercent { get; set; }
    public int QuoteValidityDays { get; set; } = 30;
    public string? QuoteTerms { get; set; }
    /// <summary>The document the consultation page offers first.</summary>
    public DocumentKind PreferredDocument { get; set; }
    /// <summary>Id of the document model. Null in settings written before models existed.</summary>
    public string? DocumentModel { get; set; }

    // Email, sent through the user's own Mailflare
    public string? MailflareUrl { get; set; }
    public string? MailflareKey { get; set; }
    public string? MailflareMailbox { get; set; }
    public string? MailFrom { get; set; }
    public string MailSubject { get; set; } = DefaultMailSubject;
    public string MailText { get; set; } = DefaultMailText;

    public const string DefaultMailSubject = "Preventivo: {progetto}";
    public const string DefaultMailText =
        "Buongiorno {contatto},\n\ngrazie per l'incontro. In allegato trova il preventivo \"{progetto}\", valido fino al {scadenza}.\n\nPer qualsiasi domanda può rispondere a questa email.\n\nA presto,\n{studio}";

    // General
    public string DatabasePath { get; set; } = "";
    public string BackupPath { get; set; } = "";
    public int BackupFrequencyDays { get; set; } = 7;
    public int BackupRetentionCount { get; set; } = 5;
}