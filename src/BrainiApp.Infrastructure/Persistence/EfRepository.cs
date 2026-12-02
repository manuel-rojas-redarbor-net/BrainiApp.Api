using BrainiApp.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BrainiApp.Infrastructure.Persistence;

internal sealed class EfRepository<TEntity>(BrainiAppDbContext dbContext) : IRepository<TEntity>
    where TEntity : class
{
    private readonly DbSet<TEntity> _set = dbContext.Set<TEntity>();

    public async Task<IReadOnlyList<TEntity>> GetByProjectAsync(int projectId, CancellationToken cancellationToken) =>
        await _set.Where(entity => EF.Property<int>(entity, "ProjectId") == projectId)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public Task<TEntity?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        _set.AsNoTracking().FirstOrDefaultAsync(entity => EF.Property<int>(entity, "Id") == id, cancellationToken);

    public async Task<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken)
    {
        _set.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task<bool> UpdateAsync(int id, TEntity entity, CancellationToken cancellationToken)
    {
        var existing = await _set.FindAsync([id], cancellationToken);
        if (existing is null) return false;
        dbContext.Entry(existing).CurrentValues.SetValues(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await _set.FindAsync([id], cancellationToken);
        if (entity is null) return false;
        _set.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
