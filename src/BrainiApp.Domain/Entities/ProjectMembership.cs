namespace BrainiApp.Domain.Entities;

public sealed class ProjectMembership
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int ProjectId { get; set; }
}
