using System.Text.Json;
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
        services.AddScoped<IUnidadeDeTrabalho, UnidadeDeTrabalhoMemoria>();
        services.AddScoped<ICargoRepository, CargoRepositoryMemoria>();
        services.AddScoped<ITrilhaRepository, TrilhaRepositoryMemoria>();
        services.AddScoped<IRevisaoRepository, RevisaoRepositoryMemoria>();
        services.AddScoped<IIndicadoresQuery, IndicadoresQueryMemoria>();
        return services;
    }
}

/// <summary>Em memória as alterações valem na hora; salvar não tem o que fazer.</summary>
public class UnidadeDeTrabalhoMemoria : IUnidadeDeTrabalho
{
    public Task SalvarAsync(CancellationToken ct = default) => Task.CompletedTask;
}

public class CargoRepositoryMemoria : ICargoRepository
{
    private readonly BaseEmMemoria _base;
    public CargoRepositoryMemoria(BaseEmMemoria b) => _base = b;

    public Task<List<Cargo>> ListarAtivosAsync(CancellationToken ct = default)
    {
        lock (_base.Trava) return Task.FromResult(_base.Cargos.Where(c => c.Ativo).OrderBy(c => c.Titulo).ToList());
    }

    public Task<Cargo?> ObterAsync(int id, CancellationToken ct = default)
    {
        lock (_base.Trava) return Task.FromResult(_base.Cargos.FirstOrDefault(c => c.Id == id && c.Ativo));
    }

    public Task<(List<Cargo> Itens, int Total)> PesquisarAsync(string? busca, int pagina, int tamanho, CancellationToken ct = default)
    {
        lock (_base.Trava)
        {
            var consulta = _base.Cargos.Where(c => c.Ativo);
            if (!string.IsNullOrWhiteSpace(busca))
            {
                var b = busca.Trim();
                consulta = consulta.Where(c => c.Titulo.Contains(b, StringComparison.OrdinalIgnoreCase)
                                            || (c.Area?.Contains(b, StringComparison.OrdinalIgnoreCase) ?? false));
            }
            var lista = consulta.OrderBy(c => c.Titulo).ToList();
            return Task.FromResult((lista.Skip((pagina - 1) * tamanho).Take(tamanho).ToList(), lista.Count));
        }
    }

    public void Adicionar(Cargo cargo)
    {
        lock (_base.Trava)
        {
            cargo.Id = _base.NovoIdCargo();
            _base.Cargos.Add(cargo);
        }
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

    public Task<Trilha?> ObterAsync(int id, CancellationToken ct = default)
    {
        lock (_base.Trava) return Task.FromResult(_base.Trilhas.FirstOrDefault(t => t.Id == id && t.Ativo));
    }

    public void Adicionar(Trilha trilha)
    {
        lock (_base.Trava)
        {
            trilha.Id = _base.NovoIdTrilha();
            foreach (var e in trilha.Etapas) e.TrilhaId = trilha.Id;
            _base.Trilhas.Add(trilha);
        }
    }

    public void SubstituirEtapas(Trilha trilha, IReadOnlyList<int> cargosEmOrdem)
    {
        lock (_base.Trava)
        {
            trilha.Etapas = cargosEmOrdem.Select((cargoId, i) => new TrilhaEtapa
            {
                Id = _base.NovoIdEtapa(),
                TrilhaId = trilha.Id,
                CargoId = cargoId,
                Ordem = i + 1,
                Trilha = trilha,
                Cargo = _base.Cargos.FirstOrDefault(c => c.Id == cargoId)
            }).ToList();
        }
    }
}

public class RevisaoRepositoryMemoria : IRevisaoRepository
{
    private readonly BaseEmMemoria _base;
    public RevisaoRepositoryMemoria(BaseEmMemoria b) => _base = b;

    public Task<RevisaoCargo?> ObterAsync(int id, CancellationToken ct = default)
    {
        lock (_base.Trava) return Task.FromResult(Completar(_base.Revisoes.FirstOrDefault(r => r.Id == id)));
    }

    public Task<RevisaoCargo?> ObterEmAndamentoAsync(int cargoId, CancellationToken ct = default)
    {
        lock (_base.Trava) return Task.FromResult(Completar(_base.Revisoes.FirstOrDefault(r => r.CargoId == cargoId && r.EmAndamento)));
    }

    public Task<List<RevisaoCargo>> ListarEmAndamentoAsync(CancellationToken ct = default)
    {
        lock (_base.Trava)
            return Task.FromResult(_base.Revisoes.Where(r => r.EmAndamento).OrderBy(r => r.AtualizadaEm).Select(r => Completar(r)!).ToList());
    }

    public void Adicionar(RevisaoCargo revisao)
    {
        lock (_base.Trava)
        {
            revisao.Id = _base.NovoIdRevisao();
            // Cópia dos dados, como aconteceria ao gravar em JSON no banco.
            revisao.Dados = JsonSerializer.Deserialize<DadosCargo>(JsonSerializer.Serialize(revisao.Dados))!;
            _base.Revisoes.Add(revisao);
        }
    }

    private RevisaoCargo? Completar(RevisaoCargo? r)
    {
        if (r is not null) r.Cargo ??= _base.Cargos.FirstOrDefault(c => c.Id == r.CargoId);
        return r;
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
