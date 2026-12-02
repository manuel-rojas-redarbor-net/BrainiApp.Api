using BrainiApp.Application.Repositories;
using BrainiApp.Domain.Entities;
using BrainiApp.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using BrainiApp.Presentation.Security;

namespace BrainiApp.Presentation.Controllers;

[ApiController, Authorize]
[Route("api/configurations")]
public sealed class ConfigurationController(IRepository<Configuration> repository, BrainiAppDbContext db) : ControllerBase
{
    [HttpGet("project/{projectId:int}")]
    public async Task<ActionResult<IReadOnlyList<Configuration>>> GetByProject(int projectId, CancellationToken cancellationToken)
    {
        if (!await CanAccess(projectId, cancellationToken)) return Forbid();
        return Ok(await repository.GetByProjectAsync(projectId, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Configuration>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await repository.GetByIdAsync(id, cancellationToken);
        if (item is null) return NotFound();
        if (!await CanAccess(item.ProjectId, cancellationToken)) return Forbid();
        return Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<Configuration>> Create(Configuration item, CancellationToken cancellationToken)
    {
        if (!await CanAccess(item.ProjectId, cancellationToken)) return Forbid();
        item.Tags ??= [];
        item.RelatedEntries ??= [];
        if (item.Title.Length > 150 || item.Context.Length > 4000 || item.Objective.Length > 4000 || item.Detail.Length > 8000 || (item.Observation?.Length ?? 0) > 4000 || (item.Prerequisites?.Length ?? 0) > 4000 || (item.Instructions?.Length ?? 0) > 4000 || item.Tags.Count > 30 || item.Tags.Any(tag => tag.Length > 100)) return BadRequest(new { message = "La entrada supera los límites permitidos." });
        if (!await KnowledgeLinks.AreValid(db, item.ProjectId, item.RelatedEntries, cancellationToken)) return BadRequest(new { message = "Una o más entradas relacionadas no existen en este proyecto." });
        item.Id = 0;
        item.RegistryDate = DateTime.UtcNow;
        item.RegistryUserName = User.Identity?.Name ?? "admin";
        item.HistoryJson = HistoryEvents.Append(null, "Created", item.RegistryUserName);
        var created = await repository.AddAsync(item, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Configuration item, CancellationToken cancellationToken)
    {
        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing is null) return NotFound();
        if (!await CanAccess(existing.ProjectId, cancellationToken) || existing.ProjectId != item.ProjectId) return Forbid();
        item.Tags ??= [];
        item.RelatedEntries ??= [];
        if (item.Title.Length > 150 || item.Context.Length > 4000 || item.Objective.Length > 4000 || item.Detail.Length > 8000 || (item.Observation?.Length ?? 0) > 4000 || (item.Prerequisites?.Length ?? 0) > 4000 || (item.Instructions?.Length ?? 0) > 4000 || item.Tags.Count > 30 || item.Tags.Any(tag => tag.Length > 100)) return BadRequest(new { message = "La entrada supera los límites permitidos." });
        if (!await KnowledgeLinks.AreValid(db, item.ProjectId, item.RelatedEntries, cancellationToken)) return BadRequest(new { message = "Una o más entradas relacionadas no existen en este proyecto." });
        item.RegistryDate = existing.RegistryDate;
        item.HistoryJson = HistoryEvents.Append(existing.HistoryJson, "Updated", User.Identity?.Name ?? "admin");
        item.Id = id;
        item.RegistryUserName = User.Identity?.Name ?? "admin";
        return await repository.UpdateAsync(id, item, cancellationToken) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        await DeleteAuthorized(id, cancellationToken);

    [HttpGet("project/{projectId:int}/favorites")]
    public async Task<IActionResult> Favorites(int projectId, CancellationToken cancellationToken)
    {
        if (!await CanAccess(projectId, cancellationToken)) return Forbid();
        return Ok((await repository.GetByProjectAsync(projectId, cancellationToken)).Where(x => x.IsFavorite));
    }

    private async Task<IActionResult> DeleteAuthorized(int id, CancellationToken cancellationToken)
    {
        var item = await repository.GetByIdAsync(id, cancellationToken);
        if (item is null) return NotFound();
        if (!await CanAccess(item.ProjectId, cancellationToken)) return Forbid();
        return await repository.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
    }

    private Task<bool> CanAccess(int projectId, CancellationToken cancellationToken) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? db.ProjectsByUser.AnyAsync(x => x.ProjectId == projectId && x.UserId == userId, cancellationToken)
            : Task.FromResult(false);
}
