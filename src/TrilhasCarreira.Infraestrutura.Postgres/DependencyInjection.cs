using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TrilhasCarreira.Dominio.Repositorios;
using TrilhasCarreira.Infraestrutura.Postgres.Repositorios;

namespace TrilhasCarreira.Infraestrutura.Postgres;

public static class DependencyInjection
{
    /// <summary>Registra o banco PostgreSQL e os repositórios.</summary>
    public static IServiceCollection AddInfraestruturaPostgres(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<TrilhasDbContext>(o => o
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IUnidadeDeTrabalho>(sp => sp.GetRequiredService<TrilhasDbContext>());
        services.AddScoped<ICargoRepository, CargoRepository>();
        services.AddScoped<ITrilhaRepository, TrilhaRepository>();
        services.AddScoped<IRevisaoRepository, RevisaoRepository>();
        services.AddScoped<IIndicadoresQuery, IndicadoresQuery>();
        return services;
    }
}
