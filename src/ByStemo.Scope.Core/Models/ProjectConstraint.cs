namespace ByStemo.Scope.Core.Models;

public class ProjectConstraint
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string ConstraintKey { get; set; } = string.Empty;
    public bool IsIncluded { get; set; }
    public string? Notes { get; set; }
}