using System.Security.Claims;
using BrainiApp.Domain.Entities;
using BrainiApp.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BrainiApp.Presentation.Controllers;

[ApiController, Route("api/projects")]
public sealed class ProjectsController(BrainiAppDbContext db) : ControllerBase
{
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var userId = UserId();
        return Ok(await db.ProjectsByUser.Where(x => x.UserId == userId).Join(db.Projects, membership => membership.ProjectId, project => project.Id, (_, project) => project).AsNoTracking().ToListAsync(cancellationToken));
    }

    [HttpGet("users/{userId:int}")]
    [Authorize]
    public async Task<IActionResult> GetByUser(int userId, CancellationToken cancellationToken) =>
        userId == UserId()
            ? Ok(await GetProjectsForUser(userId, cancellationToken))
            : User.IsInRole("Admin") ? Ok(await GetProjectsForUser(userId, cancellationToken)) : Forbid();

    [Authorize(Roles = "Admin"), HttpPost]
    public async Task<IActionResult> Create(Project project, CancellationToken cancellationToken)
    {
        if (project is null || string.IsNullOrWhiteSpace(project.ProjectName) || project.ProjectName.Trim().Length > 100 || (project.ProjectDescription?.Trim().Length ?? 0) > 200)
            return BadRequest(new { message = "Nombre o descripción del proyecto inválidos." });
        project.Id = 0;
        project.ProjectName = project.ProjectName.Trim();
        project.ProjectDescription = project.ProjectDescription?.Trim() ?? string.Empty;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Projects.Add(project);
        await db.SaveChangesAsync(cancellationToken);
        db.ProjectsByUser.Add(new ProjectMembership { UserId = UserId(), ProjectId = project.Id });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = project.Id }, project);
    }

    [Authorize(Roles = "Admin"), HttpPut("{projectId:int}/users/{userId:int}")]
    public async Task<IActionResult> Share(int projectId, int userId, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(x => x.Id == projectId, cancellationToken)) return NotFound();
        var target = await db.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (target is null) return NotFound();
        if (target.Role == "Admin") return BadRequest(new { message = "La cuenta administradora ya tiene acceso global a proyectos." });
        if (!await db.ProjectsByUser.AnyAsync(x => x.ProjectId == projectId && x.UserId == userId, cancellationToken))
        {
            db.ProjectsByUser.Add(new ProjectMembership { ProjectId = projectId, UserId = userId });
            await db.SaveChangesAsync(cancellationToken);
        }
        return NoContent();
    }

    private int UserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private Task<List<Project>> GetProjectsForUser(int userId, CancellationToken cancellationToken) =>
        db.ProjectsByUser.Where(x => x.UserId == userId).Join(db.Projects, membership => membership.ProjectId, project => project.Id, (_, project) => project).AsNoTracking().ToListAsync(cancellationToken);
}
