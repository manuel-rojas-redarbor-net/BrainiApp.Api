namespace BrainiApp.Domain.Entities;

public sealed class Project
{
    public int Id { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string ProjectDescription { get; set; } = string.Empty;
}
