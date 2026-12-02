using System.ComponentModel.DataAnnotations;

namespace BrainiApp.Domain.Entities;

public sealed class Configuration
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;
    [Required, StringLength(4000)]
    public string Context { get; set; } = string.Empty;
    [Required, StringLength(4000)]
    public string Objective { get; set; } = string.Empty;
    [Required, StringLength(8000)]
    public string Detail { get; set; } = string.Empty;
    [StringLength(4000)]
    public string? Observation { get; set; }
    [StringLength(4000)]
    public string? Prerequisites { get; set; }
    [StringLength(4000)]
    public string? Instructions { get; set; }
    public List<string> Tags { get; set; } = [];
    public List<string> RelatedEntries { get; set; } = [];
    public bool IsFavorite { get; set; }
    public string? HistoryJson { get; set; }
    public DateTime RegistryDate { get; set; }
    [StringLength(50)]
    public string RegistryUserName { get; set; } = string.Empty;
}
