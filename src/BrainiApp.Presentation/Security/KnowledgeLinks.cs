using BrainiApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BrainiApp.Presentation.Security;

public static class KnowledgeLinks
{
    public static async Task<bool> AreValid(BrainiAppDbContext db, int projectId, IEnumerable<string> links, CancellationToken cancellationToken)
    {
        foreach (var link in links.Distinct())
        {
            var parts = link.Split(':', 2);
            if (parts.Length != 2 || !int.TryParse(parts[1], out var id)) return false;
            var exists = parts[0] switch
            {
                "error" => await db.Errors.AnyAsync(x => x.Id == id && x.ProjectId == projectId, cancellationToken),
                "configuration" => await db.Configurations.AnyAsync(x => x.Id == id && x.ProjectId == projectId, cancellationToken),
                "adr" => await db.ADRDecisions.AnyAsync(x => x.Id == id && x.ProjectId == projectId, cancellationToken),
                _ => false,
            };
            if (!exists) return false;
        }
        return true;
    }
}
