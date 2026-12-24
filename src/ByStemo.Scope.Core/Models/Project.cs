namespace ByStemo.Scope.Core.Models;

public class Project
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string Title { get; set; } = string.Empty;
    public ProjectType ProjectType { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Draft;
    public decimal? BudgetIndicative { get; set; }
    public int? EstimatedDays { get; set; }
    public decimal? EstimatedCost { get; set; }
    public decimal? FinalCost { get; set; }
    public decimal Discount { get; set; }
    public PaymentMode? PaymentMode { get; set; }
    public string? Notes { get; set; }
    public string? TranscriptPath { get; set; }
    public string? AudioPath { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Client? Client { get; set; }
    public List<ProjectFeature> ProjectFeatures { get; set; } = new();
    public List<ProjectConstraint> Constraints { get; set; } = new();
    /// <summary>Features that are part of the price: "Won't" ones are listed but left for later.</summary>
    public IEnumerable<ProjectFeature> PricedFeatures => ProjectFeatures.Where(pf => pf.Priority != FeaturePriority.Wont);

    public bool Includes(string constraintKey) => Constraints.Any(c => c.ConstraintKey == constraintKey && c.IsIncluded);

    /// <summary>Pages or screens to design, with the notes taken during the meeting.</summary>
    public List<ProjectPage> Pages { get; set; } = new();

    public List<QuickNote> QuickNotes { get; set; } = new();

    /// <summary>Answers to the guided questions, by question key.</summary>
    public Dictionary<string, string> Answers { get; set; } = new();

    public List<Scenario> Scenarios { get; set; } = new();
    public List<Quote> Quotes { get; set; } = new();
}