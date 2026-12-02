using System.ComponentModel.DataAnnotations;

namespace BrainiApp.Domain.Entities;

public sealed class ErrorRecord
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    [Required, StringLength(150)]
    public string ErrorTitle { get; set; } = string.Empty;
    [StringLength(4000)]
    public string? ErrorMessage { get; set; }
    [StringLength(4000)]
    public string? ErrorOrigin { get; set; }
    [StringLength(4000)]
    public string? RootCause { get; set; }
    [Required, StringLength(4000)]
    public string ErrorSolution { get; set; } = string.Empty;
    [StringLength(100)]
    public string Status { get; set; } = "Pending";
    [StringLength(200)]
    public string? Environment { get; set; }
    public List<string> Tags { get; set; } = [];
    public List<string> RelatedEntries { get; set; } = [];
    public bool IsFavorite { get; set; }
    public string? HistoryJson { get; set; }
    public DateTime RegistryDate { get; set; }
    [StringLength(50)]
    public string RegistryUserName { get; set; } = string.Empty;
}
