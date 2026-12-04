using TrilhasCarreira.Dominio.Entidades;
using TrilhasCarreira.Dominio.Regras;
using TrilhasCarreira.Dominio.Repositorios;

namespace TrilhasCarreira.Web.Servicos;

public record ItemTrilha(int Id, string Nome, string? Area, int QuantidadeCargos, int Colaboradores, string Caminho);

public class TrilhaService
{
    private readonly ITrilhaRepository _trilhas;
    private readonly ICargoRepository _cargos;
    private readonly IIndicadoresQuery _indicadores;
    private readonly IUnidadeDeTrabalho _uow;

    public TrilhaService(ITrilhaRepository trilhas, ICargoRepository cargos, IIndicadoresQuery indicadores, IUnidadeDeTrabalho uow)
    {
        _trilhas = trilhas;
        _cargos = cargos;
        _indicadores = indicadores;
        _uow = uow;
    }

    /// <summary>Lista da aba "Cadastre uma trilha". É também a fonte do indicador "Trilhas cadastradas".</summary>
    public async Task<List<ItemTrilha>> ListarAsync(string? busca, CancellationToken ct = default)
    {
        var trilhas = await _trilhas.ListarAtivasAsync(ct);
        var entradas = await PortasDeEntradaAsync(ct);
        var prefixo = entradas.Count == 0 ? "" : string.Join(" ou ", entradas.Select(c => c.Titulo)) + " → ";
        var colaboradores = (await _indicadores.ColaboradoresPorTrilhaAsync(ct)).ToDictionary(x => x.Id, x => x.Quantidade);

        return trilhas
            .Where(t => string.IsNullOrWhiteSpace(busca)
                        || t.Nome.Contains(busca.Trim(), StringComparison.OrdinalIgnoreCase)
                        || (t.Area?.Contains(busca.Trim(), StringComparison.OrdinalIgnoreCase) ?? false))
            .Select(t => new ItemTrilha(t.Id, t.Nome, t.Area, t.Etapas.Count,
                colaboradores.GetValueOrDefault(t.Id),
                prefixo + string.Join(" → ", t.EtapasOrdenadas.Select(e => e.Cargo?.Titulo ?? "?"))))
            .OrderBy(t => t.Nome)
            .ToList();
    }

    /// <summary>Cargos publicados marcados como porta de entrada, na ordem em que foram cadastrados.</summary>
    public async Task<List<Cargo>> PortasDeEntradaAsync(CancellationToken ct = default) =>
        (await _cargos.ListarAtivosAsync(ct)).Where(c => c.Publicado && c.PortaDeEntrada).OrderBy(c => c.Id).ToList();

    /// <summary>Cria (id nulo) ou altera uma trilha. Os cargos vêm na ordem da trilha.</summary>
    public async Task<(Resultado Resultado, int? TrilhaId)> SalvarAsync(int? id, string nome, string? area, string? descricao,
        IReadOnlyList<int> cargosEmOrdem, CancellationToken ct = default)
    {
        var erros = RegrasTrilha.Erros(nome, cargosEmOrdem);
        var ativos = (await _cargos.ListarAtivosAsync(ct)).ToDictionary(c => c.Id);
        if (cargosEmOrdem.Any(c => !ativos.ContainsKey(c)))
            erros.Add("Algum cargo da trilha foi excluído. Revise as etapas.");
        foreach (var entrada in cargosEmOrdem.Where(c => ativos.TryGetValue(c, out var cargo) && cargo.PortaDeEntrada))
            erros.Add($"{ativos[entrada].Titulo} já é porta de entrada de todas as trilhas. Retire-o das etapas.");
        if (erros.Count > 0) return (Resultado.Falha(erros), id);

        var agora = DateTime.UtcNow;
        Trilha trilha;
        if (id is int existente)
        {
            trilha = await _trilhas.ObterAsync(existente, ct) ?? throw new KeyNotFoundException("Trilha não encontrada.");
        }
        else
        {
            trilha = new Trilha { CriadoEm = agora, Ativo = true };
            _trilhas.Adicionar(trilha);
        }

        trilha.Nome = nome.Trim();
        trilha.Area = string.IsNullOrWhiteSpace(area) ? null : area.Trim();
        trilha.Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
        trilha.AtualizadoEm = agora;
        _trilhas.SubstituirEtapas(trilha, cargosEmOrdem);
        await _uow.SalvarAsync(ct);

        var avisos = RegrasTrilha.AvisosSalariais(cargosEmOrdem.Select(c => ativos[c]).ToList());
        return (Resultado.Ok(avisos), trilha.Id);
    }

    /// <summary>Exclusão lógica: a trilha sai das telas e dos indicadores.</summary>
    public async Task<Resultado> ExcluirAsync(int id, CancellationToken ct = default)
    {
        var trilha = await _trilhas.ObterAsync(id, ct);
        if (trilha is null) return Resultado.Falha("Trilha não encontrada.");
        trilha.Ativo = false;
        trilha.AtualizadoEm = DateTime.UtcNow;
        await _uow.SalvarAsync(ct);
        return Resultado.Ok();
    }
}
