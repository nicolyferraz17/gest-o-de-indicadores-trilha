using Microsoft.Extensions.DependencyInjection;
using TrilhasCarreira.Dominio.Entidades;
using TrilhasCarreira.Dominio.Repositorios;

namespace TrilhasCarreira.Infraestrutura.Memoria;

public static class DependencyInjection
{
    /// <summary>Registra o banco em memória (demonstração e testes).</summary>
    public static IServiceCollection AddInfraestruturaMemoria(this IServiceCollection services, bool gerarDemonstracao)
    {
        services.AddSingleton(new BaseEmMemoria(gerarDemonstracao));
        services.AddScoped<ICargoRepository, CargoRepositoryMemoria>();
        services.AddScoped<ITrilhaRepository, TrilhaRepositoryMemoria>();
        services.AddScoped<IIndicadoresQuery, IndicadoresQueryMemoria>();
        return services;
    }
}

public class CargoRepositoryMemoria : ICargoRepository
{
    private readonly BaseEmMemoria _base;
    public CargoRepositoryMemoria(BaseEmMemoria b) => _base = b;

    public Task<List<Cargo>> ListarAtivosAsync(CancellationToken ct = default)
    {
        lock (_base.Trava) return Task.FromResult(_base.Cargos.Where(c => c.Ativo).OrderBy(c => c.Titulo).ToList());
    }
}

public class TrilhaRepositoryMemoria : ITrilhaRepository
{
    private readonly BaseEmMemoria _base;
    public TrilhaRepositoryMemoria(BaseEmMemoria b) => _base = b;

    public Task<List<Trilha>> ListarAtivasAsync(CancellationToken ct = default)
    {
        lock (_base.Trava) return Task.FromResult(_base.Trilhas.Where(t => t.Ativo).OrderBy(t => t.Nome).ToList());
    }
}

public class IndicadoresQueryMemoria : IIndicadoresQuery
{
    private readonly BaseEmMemoria _base;
    public IndicadoresQueryMemoria(BaseEmMemoria b) => _base = b;

    private HashSet<int> ColaboradoresAtivos() => _base.Colaboradores.Where(c => c.Ativo).Select(c => c.Id).ToHashSet();
    private HashSet<int> CargosAtivos() => _base.Cargos.Where(c => c.Ativo).Select(c => c.Id).ToHashSet();

    public Task<int> ColaboradoresEmTrilhasAsync(CancellationToken ct = default)
    {
        lock (_base.Trava)
        {
            var ativos = ColaboradoresAtivos();
            var trilhas = _base.Trilhas.Where(t => t.Ativo).Select(t => t.Id).ToHashSet();
            return Task.FromResult(_base.Inscricoes.Where(i => ativos.Contains(i.ColaboradorId) && trilhas.Contains(i.TrilhaId))
                .Select(i => i.ColaboradorId).Distinct().Count());
        }
    }

    public Task<int> ColaboradoresComCargoAsync(CancellationToken ct = default)
    {
        lock (_base.Trava) return Task.FromResult(_base.Colaboradores.Count(c => c.Ativo && c.CargoAtualId != null));
    }

    public Task<List<ContagemPorItem>> ColaboradoresPorTrilhaAsync(CancellationToken ct = default)
    {
        lock (_base.Trava)
        {
            var ativos = ColaboradoresAtivos();
            return Task.FromResult(_base.Trilhas.Where(t => t.Ativo)
                .Select(t => new ContagemPorItem(t.Id, t.Nome, _base.Inscricoes.Count(i => i.TrilhaId == t.Id && ativos.Contains(i.ColaboradorId))))
                .OrderByDescending(x => x.Quantidade).ThenBy(x => x.Nome).ToList());
        }
    }

    public Task<List<ContagemPorItem>> ColaboradoresPorCargoAsync(int limite, CancellationToken ct = default)
    {
        lock (_base.Trava)
            return Task.FromResult(_base.Cargos.Where(c => c.Ativo)
                .Select(c => new ContagemPorItem(c.Id, c.Titulo, _base.Colaboradores.Count(k => k.Ativo && k.CargoAtualId == c.Id)))
                .OrderByDescending(x => x.Quantidade).ThenBy(x => x.Nome).Take(limite).ToList());
    }

    public Task<List<ContagemPorItem>> CargosMaisVistosAsync(DateTime desde, int limite, CancellationToken ct = default)
    {
        lock (_base.Trava)
        {
            var ativos = CargosAtivos();
            return Task.FromResult(_base.Visualizacoes.Where(v => v.Data >= desde && ativos.Contains(v.CargoId))
                .GroupBy(v => v.CargoId)
                .Select(g => new ContagemPorItem(g.Key, _base.Cargos.First(c => c.Id == g.Key).Titulo, g.Count()))
                .OrderByDescending(x => x.Quantidade).ThenBy(x => x.Nome).Take(limite).ToList());
        }
    }

    public Task<List<ContagemPorItem>> CargosMaisFavoritadosAsync(int limite, CancellationToken ct = default)
    {
        lock (_base.Trava)
        {
            var ativos = CargosAtivos();
            return Task.FromResult(_base.Favoritos.Where(f => ativos.Contains(f.CargoId))
                .GroupBy(f => f.CargoId)
                .Select(g => new ContagemPorItem(g.Key, _base.Cargos.First(c => c.Id == g.Key).Titulo, g.Count()))
                .OrderByDescending(x => x.Quantidade).ThenBy(x => x.Nome).Take(limite).ToList());
        }
    }
}
