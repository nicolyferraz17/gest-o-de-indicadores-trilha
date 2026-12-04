using Microsoft.Extensions.Options;
using TrilhasCarreira.Dominio.Regras;
using TrilhasCarreira.Dominio.Repositorios;

namespace TrilhasCarreira.Web.Servicos;

public record PainelIndicadores(
    int TrilhasCadastradas,
    int ColaboradoresEmTrilhas,
    int CargosCadastrados,
    int ColaboradoresEmCargos,
    int CargosSemTrilha,
    int ColaboradoresEmCargosSemTrilha,
    ResumoAcoes Acoes,
    IReadOnlyList<ContagemPorItem> ColaboradoresPorTrilha,
    IReadOnlyList<ContagemPorItem> ColaboradoresPorCargo,
    IReadOnlyList<ContagemPorItem> CargosMaisVistos,
    IReadOnlyList<ContagemPorItem> CargosMaisFavoritados,
    int DiasCargosMaisVistos);

/// <summary>Cargos publicados com pelo menos uma tag de ação necessária, e a contagem por tag.</summary>
public record ResumoAcoes(int TotalCargos, int SemTrilha, int CadastroIncompleto, int Desatualizado);

public class IndicadoresService
{
    private readonly ITrilhaRepository _trilhas;
    private readonly ICargoRepository _cargos;
    private readonly IIndicadoresQuery _consultas;
    private readonly TimeProvider _relogio;
    private readonly IndicadoresOptions _opcoes;
    private readonly RegrasAcoesOptions _regrasAcoes;

    public IndicadoresService(ITrilhaRepository trilhas, ICargoRepository cargos, IIndicadoresQuery consultas,
        TimeProvider relogio, IOptions<IndicadoresOptions> opcoes, IOptions<RegrasAcoesOptions> regrasAcoes)
    {
        _trilhas = trilhas;
        _cargos = cargos;
        _consultas = consultas;
        _relogio = relogio;
        _opcoes = opcoes.Value;
        _regrasAcoes = regrasAcoes.Value;
    }

    public async Task<PainelIndicadores> MontarAsync(CancellationToken ct = default)
    {
        var desde = _relogio.GetUtcNow().UtcDateTime.AddDays(-_opcoes.DiasCargosMaisVistos);
        var trilhas = await _trilhas.ListarAtivasAsync(ct);
        var publicados = (await _cargos.ListarAtivosAsync(ct)).Where(c => c.Publicado).ToList();
        var colaboradoresPorCargo = (await _consultas.ColaboradoresPorCargoAsync(int.MaxValue, ct))
            .ToDictionary(x => x.Id, x => x.Quantidade);

        // Cargos publicados que não estão em nenhuma trilha ativa (pendência de construção de trilha).
        var semTrilha = publicados.Where(c => !RegrasAcoes.EstaEmTrilha(c, trilhas)).ToList();

        var hoje = _relogio.Hoje();
        var tags = publicados
            .Select(c => RegrasAcoes.Avaliar(c, trilhas, hoje, _regrasAcoes.MesesParaDesatualizado).Tags)
            .ToList();
        var acoes = new ResumoAcoes(
            tags.Count(t => t.Count > 0),
            tags.Count(t => t.Contains(TagAcao.SemTrilha)),
            tags.Count(t => t.Contains(TagAcao.CadastroIncompleto)),
            tags.Count(t => t.Contains(TagAcao.Desatualizado)));

        return new PainelIndicadores(
            TrilhasCadastradas: trilhas.Count,
            ColaboradoresEmTrilhas: await _consultas.ColaboradoresEmTrilhasAsync(ct),
            CargosCadastrados: publicados.Count,
            ColaboradoresEmCargos: await _consultas.ColaboradoresComCargoAsync(ct),
            CargosSemTrilha: semTrilha.Count,
            ColaboradoresEmCargosSemTrilha: semTrilha.Sum(c => colaboradoresPorCargo.GetValueOrDefault(c.Id)),
            Acoes: acoes,
            ColaboradoresPorTrilha: await _consultas.ColaboradoresPorTrilhaAsync(ct),
            ColaboradoresPorCargo: await _consultas.ColaboradoresPorCargoAsync(10, ct),
            CargosMaisVistos: await _consultas.CargosMaisVistosAsync(desde, 10, ct),
            CargosMaisFavoritados: await _consultas.CargosMaisFavoritadosAsync(10, ct),
            DiasCargosMaisVistos: _opcoes.DiasCargosMaisVistos);
    }
}
