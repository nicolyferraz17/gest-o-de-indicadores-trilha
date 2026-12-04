using TrilhasCarreira.Dominio.Entidades;

namespace TrilhasCarreira.Dominio.Repositorios;

public interface ICargoRepository
{
    /// <summary>Cargos ativos (publicados ou não).</summary>
    Task<List<Cargo>> ListarAtivosAsync(CancellationToken ct = default);
}

public interface ITrilhaRepository
{
    /// <summary>Trilhas ativas com etapas e cargos carregados.</summary>
    Task<List<Trilha>> ListarAtivasAsync(CancellationToken ct = default);
}

public record ContagemPorItem(int Id, string Nome, int Quantidade);

/// <summary>Consultas agregadas do painel de Indicadores (somente leitura).</summary>
public interface IIndicadoresQuery
{
    Task<int> ColaboradoresEmTrilhasAsync(CancellationToken ct = default);
    Task<int> ColaboradoresComCargoAsync(CancellationToken ct = default);
    Task<List<ContagemPorItem>> ColaboradoresPorTrilhaAsync(CancellationToken ct = default);
    Task<List<ContagemPorItem>> ColaboradoresPorCargoAsync(int limite, CancellationToken ct = default);
    Task<List<ContagemPorItem>> CargosMaisVistosAsync(DateTime desde, int limite, CancellationToken ct = default);
    Task<List<ContagemPorItem>> CargosMaisFavoritadosAsync(int limite, CancellationToken ct = default);
}
