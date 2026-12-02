using BrainiApp.Application.Repositories;
using BrainiApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BrainiApp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<BrainiAppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("BrainiAppDB")));
        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        return services;
    }
}
