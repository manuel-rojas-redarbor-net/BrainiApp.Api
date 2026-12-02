using System.ComponentModel.DataAnnotations;

namespace BrainiApp.Domain.Entities;

public sealed class ADRDecision
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;
    [Required, StringLength(8000)]
    public string Analysis { get; set; } = string.Empty;
    [Required, StringLength(4000)]
    public string DecisionTaken { get; set; } = string.Empty;
    [StringLength(4000)]
    public string? Context { get; set; }
    [StringLength(4000)]
    public string? Alternatives { get; set; }
    [StringLength(4000)]
    public string? Consequences { get; set; }
    [StringLength(100)]
    public string Status { get; set; } = "Proposed";
    public List<string> Tags { get; set; } = [];
    public List<string> RelatedEntries { get; set; } = [];
    public bool IsFavorite { get; set; }
    public string? HistoryJson { get; set; }
    public DateTime RegistryDate { get; set; }
    [StringLength(50)]
    public string RegistryUserName { get; set; } = string.Empty;
}
