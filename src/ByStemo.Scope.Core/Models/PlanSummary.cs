namespace ByStemo.Scope.Core.Models;

public sealed record PlanLine(string Name, string Text);

public sealed record PlanSection(string Title, List<PlanLine> Lines);

/// <summary>What was gathered in a consultation, as titled lists to read.</summary>
public static class PlanSummary
{
    /// <summary>Everything, for the consultant.</summary>
    public static List<PlanSection> Internal(Project project) => NotEmpty(
        Notes("Punti da chiarire", project, NoteKind.ToClarify),
        Notes("Deciso con il cliente", project, NoteKind.Decided),
        Notes("Appunti della consulenza", project, NoteKind.Note),
        Pages(project),
        new("Appunti sulle funzionalità", project.ProjectFeatures.Where(pf => !string.IsNullOrWhiteSpace(pf.Notes)).Select(ToLine).ToList()),
        Answers(project, _ => true));

    /// <summary>What came out of the meeting, to send to the client. Loose notes stay with the consultant.</summary>
    public static List<PlanSection> ForClient(Project project) => NotEmpty(
            new("Deciso insieme", project.QuickNotes.Where(note => note.Kind == NoteKind.Decided).Select(note => new PlanLine(note.Text, string.Empty)).ToList()),
            new("Da chiarire", project.QuickNotes.Where(note => note.Kind == NoteKind.ToClarify).Select(note => note.Text)
                .Concat(project.Pages.Where(page => page.ToClarify).Select(page => $"Pagina {page.Name}"))
                .Concat(GuidedQuestions.For(project.ProjectType)
                    .Where(question => project.Answers.GetValueOrDefault(question.Key) == GuidedQuestions.ToClarify).Select(question => question.Text))
                .Select(text => new PlanLine(text, string.Empty)).ToList()))
        .Concat(Agreed(project)).ToList();

    /// <summary>What is agreed so far, to read with the client. No prices.</summary>
    public static List<PlanSection> Agreed(Project project) => NotEmpty(
        new("Cosa facciamo", project.PricedFeatures.Select(ToLine).ToList()),
        new("Rimandato a dopo", project.ProjectFeatures.Where(pf => pf.Priority == FeaturePriority.Wont).Select(ToLine).ToList()),
        new("Incluso nel progetto", project.Constraints.Where(x => x.IsIncluded)
            .Select(x => new PlanLine(Labels.ForConstraint(x.ConstraintKey), string.Empty)).ToList()),
        Pages(project),
        Answers(project, answer => answer != GuidedQuestions.ToClarify));

    private static List<PlanSection> NotEmpty(params PlanSection[] sections)
        => sections.Where(section => section.Lines.Count > 0).ToList();

    private static PlanLine ToLine(ProjectFeature pf) => new(pf.Feature?.Name ?? string.Empty, pf.Notes?.Trim() ?? string.Empty);

    private static PlanSection Notes(string title, Project project, NoteKind kind)
        => new(title, project.QuickNotes.Where(note => note.Kind == kind)
            .Select(note => new PlanLine(note.Text, note.CreatedAt.ToString("dd/MM/yyyy HH:mm"))).ToList());

    private static PlanSection Pages(Project project) => new("Pagine", project.Pages.Select(page =>
    {
        var features = project.ProjectFeatures.Where(pf => page.FeatureIds.Contains(pf.FeatureId)).Select(pf => pf.Feature?.Name).ToList();
        var lines = new[]
        {
            page.ToClarify ? "Da chiarire" : null,
            page.Notes?.Trim(),
            features.Count > 0 ? $"Funzionalità: {string.Join(", ", features)}" : null
        };
        return new PlanLine(string.IsNullOrWhiteSpace(page.Name) ? "Senza nome" : page.Name,
            string.Join(Environment.NewLine, lines.Where(line => !string.IsNullOrEmpty(line))));
    }).ToList());

    private static PlanSection Answers(Project project, Func<string, bool> include)
        => new("Risposte del cliente", GuidedQuestions.For(project.ProjectType)
            .Where(question => project.Answers.TryGetValue(question.Key, out var answer) && include(answer))
            .Select(question => new PlanLine(question.Text, project.Answers[question.Key])).ToList());
}
