using TrilhasCarreira.Dominio.Entidades;

namespace TrilhasCarreira.Dominio.Repositorios;

public interface ICargoRepository
{
    /// <summary>Cargos ativos (publicados ou não).</summary>
    Task<List<Cargo>> ListarAtivosAsync(CancellationToken ct = default);
    Task<Cargo?> ObterAsync(int id, CancellationToken ct = default);
    /// <summary>Busca por título ou área, em ordem alfabética.</summary>
    Task<(List<Cargo> Itens, int Total)> PesquisarAsync(string? busca, int pagina, int tamanho, CancellationToken ct = default);
    void Adicionar(Cargo cargo);
}

public interface ITrilhaRepository
{
    /// <summary>Trilhas ativas com etapas e cargos carregados.</summary>
    Task<List<Trilha>> ListarAtivasAsync(CancellationToken ct = default);
    Task<Trilha?> ObterAsync(int id, CancellationToken ct = default);
    void Adicionar(Trilha trilha);
    /// <summary>Troca as etapas da trilha pelas informadas, na ordem da lista.</summary>
    void SubstituirEtapas(Trilha trilha, IReadOnlyList<int> cargosEmOrdem);
}

public interface IRevisaoRepository
{
    Task<RevisaoCargo?> ObterAsync(int id, CancellationToken ct = default);
    /// <summary>Revisão em andamento (rascunho ou aguardando aprovação) do cargo, se houver.</summary>
    Task<RevisaoCargo?> ObterEmAndamentoAsync(int cargoId, CancellationToken ct = default);
    Task<List<RevisaoCargo>> ListarEmAndamentoAsync(CancellationToken ct = default);
    void Adicionar(RevisaoCargo revisao);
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

public interface IUnidadeDeTrabalho
{
    Task SalvarAsync(CancellationToken ct = default);
}
