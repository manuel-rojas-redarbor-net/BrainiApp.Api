using System.Security.Cryptography;
using System.Net.Mail;
using BrainiApp.Domain.Entities;
using BrainiApp.Infrastructure.Persistence;
using BrainiApp.Presentation.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BrainiApp.Presentation.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(BrainiAppDbContext db, TokenService tokens) : ControllerBase
{
    private static readonly string DummyPasswordHash = HashPassword(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

    [AllowAnonymous, EnableRateLimiting("login"), HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserName) || request.UserName.Length > 150 || string.IsNullOrEmpty(request.Password) || request.Password.Length > 256)
            return Unauthorized(new { message = "Usuario o contraseña incorrectos." });
        var login = request.UserName.Trim();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.UserName.Trim() == login || x.UserEmail.Trim() == login, cancellationToken);
        if (user is null) { _ = VerifyPassword(request.Password, DummyPasswordHash); return Unauthorized(new { message = "Usuario o contraseña incorrectos." }); }
        if (!VerifyPassword(request.Password, user.UserPassword)) return Unauthorized(new { message = "Usuario o contraseña incorrectos." });
        return Ok(new { token = tokens.Create(user), user = new { id = user.Id, userName = user.UserName.Trim(), email = user.UserEmail.Trim(), role = user.Role } });
    }

    [Authorize, HttpGet("me")]
    public IActionResult Me() => Ok(new { id = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, userName = User.Identity?.Name, role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value });

    [Authorize(Roles = "Admin"), HttpPost("users")]
    public async Task<IActionResult> CreateUser(CreateUserRequest request, CancellationToken cancellationToken)
    {
        if (request is null) return BadRequest(new { message = "Los datos de usuario son obligatorios." });
        if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Nombre, correo y contraseña son obligatorios." });
        if (request.Password.Length is < 12 or > 256) return BadRequest(new { message = "La contraseña debe tener entre 12 y 256 caracteres." });
        var username = request.UserName.Trim().ToLowerInvariant();
        var email = request.Email.Trim().ToLowerInvariant();
        if (username.Length is < 3 or > 50 || email.Length > 150) return BadRequest(new { message = "Nombre de usuario o correo fuera del rango permitido." });
        if (username.Any(char.IsControl) || email.Any(char.IsControl)) return BadRequest(new { message = "El usuario y el correo contienen caracteres inválidos." });
        if (!MailAddress.TryCreate(email, out _)) return BadRequest(new { message = "El correo no tiene un formato válido." });
        if (request.ProjectIds is null || request.ProjectIds.Length > 100) return BadRequest(new { message = "La asignación de proyectos no es válida." });
        var projectIds = request.ProjectIds.Distinct().ToArray();
        var validIds = await db.Projects.Where(x => projectIds.Contains(x.Id)).Select(x => x.Id).ToListAsync(cancellationToken);
        if (validIds.Count != projectIds.Length) return BadRequest(new { message = "Uno o más proyectos no existen." });
        var user = new AppUser { UserName = username, UserEmail = email, UserPassword = HashPassword(request.Password), Role = "User" };
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            db.Users.Add(user);
            await db.SaveChangesAsync(cancellationToken);
            db.ProjectsByUser.AddRange(validIds.Select(projectId => new ProjectMembership { UserId = user.Id, ProjectId = projectId }));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            if (await DuplicateExists(username, email, cancellationToken)) return Conflict(new { message = "El usuario o correo ya existe." });
            throw;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        return CreatedAtAction(nameof(Users), new { id = user.Id }, new { id = user.Id, userName = username, email, role = user.Role });
    }

    [Authorize(Roles = "Admin"), HttpPut("users/{id:int}/password")]
    public async Task<IActionResult> ResetUserPassword(int id, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        if (request is null) return BadRequest(new { message = "La contraseña es obligatoria." });
        if (request.Password is null || request.Password.Length is < 12 or > 256)
            return BadRequest(new { message = "La contraseña debe tener entre 12 y 256 caracteres." });
        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (user is null) return NotFound();
        if (id == CurrentUserId()) return BadRequest(new { message = "Usa la función de cambio de contraseña de tu propia cuenta." });
        user.UserPassword = HashPassword(request.Password);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin"), HttpGet("users")]
    public async Task<IActionResult> Users(CancellationToken cancellationToken)
    {
        return Ok(await db.Users.AsNoTracking().Select(x => new UserListItem(
            x.Id,
            x.UserName.Trim(),
            x.UserEmail.Trim(),
            x.Role,
            db.ProjectsByUser.Where(membership => membership.UserId == x.Id).Select(membership => membership.ProjectId).ToArray()))
            .ToListAsync(cancellationToken));
    }

    [Authorize(Roles = "Admin"), HttpPut("users/{id:int}/projects")]
    public async Task<IActionResult> UpdateUserProjects(int id, UpdateProjectsRequest request, CancellationToken cancellationToken)
    {
        if (request is null) return BadRequest(new { message = "La asignación de proyectos es obligatoria." });
        if (!await db.Users.AnyAsync(x => x.Id == id, cancellationToken)) return NotFound();
        if (request.ProjectIds is null) return BadRequest(new { message = "La asignación de proyectos no es válida." });
        var projectIds = request.ProjectIds;
        if (projectIds.Length > 100) return BadRequest(new { message = "La asignación de proyectos no es válida." });
        var requestedIds = projectIds.Distinct().ToArray();
        var validIds = await db.Projects.Where(x => requestedIds.Contains(x.Id)).Select(x => x.Id).ToListAsync(cancellationToken);
        if (validIds.Count != requestedIds.Length) return BadRequest(new { message = "Uno o más proyectos no existen." });
        var memberships = await db.ProjectsByUser.Where(x => x.UserId == id).ToListAsync(cancellationToken);
        db.ProjectsByUser.RemoveRange(memberships.Where(x => !validIds.Contains(x.ProjectId)));
        var existingIds = memberships.Select(x => x.ProjectId).ToHashSet();
        var additions = validIds.Where(x => !existingIds.Contains(x)).Select(x => new ProjectMembership { UserId = id, ProjectId = x }).ToArray();
        if (additions.Length > 0) db.ProjectsByUser.AddRange(additions);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Admin"), HttpDelete("users/{id:int}")]
    public async Task<IActionResult> DeleteUser(int id, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (user is null) return NotFound();
        if (id == CurrentUserId()) return BadRequest(new { message = "No puedes eliminar tu propia cuenta." });
        if (user.Role == "Admin") return BadRequest(new { message = "No se puede eliminar la cuenta administradora." });
        var memberships = await db.ProjectsByUser.Where(x => x.UserId == id).ToListAsync(cancellationToken);
        db.ProjectsByUser.RemoveRange(memberships);
        db.Users.Remove(user);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    public static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 310_000, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2-sha256$310000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string stored)
    {
        var parts = stored.Trim().Split('$');
        if (parts.Length != 4 || parts[0] != "pbkdf2-sha256" || !int.TryParse(parts[1], out var iterations)) return false;
        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException) { return false; }
    }

    private int CurrentUserId() => int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;
    private async Task<bool> DuplicateExists(string userName, string email, CancellationToken cancellationToken)
    {
        var users = await db.Users.AsNoTracking().Select(x => new { x.UserName, x.UserEmail }).ToListAsync(cancellationToken);
        return users.Any(x => x.UserName.Trim().Equals(userName, StringComparison.OrdinalIgnoreCase) || x.UserEmail.Trim().Equals(email, StringComparison.OrdinalIgnoreCase));
    }
}

public sealed record LoginRequest(string UserName, string Password);
public sealed record CreateUserRequest(string UserName, string Email, string Password, int[] ProjectIds);
public sealed record UpdateProjectsRequest(int[] ProjectIds);
public sealed record UserListItem(int Id, string UserName, string Email, string Role, int[] ProjectIds);
public sealed record ResetPasswordRequest(string Password);
