using Microsoft.Extensions.Options;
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
    int RevisoesPendentes,
    IReadOnlyList<ContagemPorItem> ColaboradoresPorTrilha,
    IReadOnlyList<ContagemPorItem> ColaboradoresPorCargo,
    IReadOnlyList<ContagemPorItem> CargosMaisVistos,
    IReadOnlyList<ContagemPorItem> CargosMaisFavoritados,
    int DiasCargosMaisVistos);

public record CargoSemTrilha(int Id, string Titulo, string? Area, string? Familia, int Colaboradores);

public class IndicadoresService
{
    private readonly ITrilhaRepository _trilhas;
    private readonly ICargoRepository _cargos;
    private readonly IRevisaoRepository _revisoes;
    private readonly IIndicadoresQuery _consultas;
    private readonly AcoesNecessariasService _acoes;
    private readonly TimeProvider _relogio;
    private readonly IndicadoresOptions _opcoes;

    public IndicadoresService(ITrilhaRepository trilhas, ICargoRepository cargos, IRevisaoRepository revisoes,
        IIndicadoresQuery consultas, AcoesNecessariasService acoes, TimeProvider relogio, IOptions<IndicadoresOptions> opcoes)
    {
        _trilhas = trilhas;
        _cargos = cargos;
        _revisoes = revisoes;
        _consultas = consultas;
        _acoes = acoes;
        _relogio = relogio;
        _opcoes = opcoes.Value;
    }

    public async Task<PainelIndicadores> MontarAsync(CancellationToken ct = default)
    {
        var desde = _relogio.GetUtcNow().UtcDateTime.AddDays(-_opcoes.DiasCargosMaisVistos);
        var cargos = await _cargos.ListarAtivosAsync(ct);
        var semTrilha = await CargosSemTrilhaAsync(ct);

        return new PainelIndicadores(
            TrilhasCadastradas: (await _trilhas.ListarAtivasAsync(ct)).Count,
            ColaboradoresEmTrilhas: await _consultas.ColaboradoresEmTrilhasAsync(ct),
            CargosCadastrados: cargos.Count(c => c.Publicado),
            ColaboradoresEmCargos: await _consultas.ColaboradoresComCargoAsync(ct),
            CargosSemTrilha: semTrilha.Count,
            ColaboradoresEmCargosSemTrilha: semTrilha.Sum(c => c.Colaboradores),
            Acoes: await _acoes.ResumoAsync(ct),
            RevisoesPendentes: (await _revisoes.ListarEmAndamentoAsync(ct)).Count(r => r.Status == Dominio.Entidades.StatusRevisao.AguardandoAprovacao),
            ColaboradoresPorTrilha: await _consultas.ColaboradoresPorTrilhaAsync(ct),
            ColaboradoresPorCargo: await _consultas.ColaboradoresPorCargoAsync(10, ct),
            CargosMaisVistos: await _consultas.CargosMaisVistosAsync(desde, 10, ct),
            CargosMaisFavoritados: await _consultas.CargosMaisFavoritadosAsync(10, ct),
            DiasCargosMaisVistos: _opcoes.DiasCargosMaisVistos);
    }

    /// <summary>Cargos publicados que não estão em nenhuma trilha ativa (pendência de construção de trilha).</summary>
    public async Task<List<CargoSemTrilha>> CargosSemTrilhaAsync(CancellationToken ct = default)
    {
        var trilhas = await _trilhas.ListarAtivasAsync(ct);
        var porCargo = (await _consultas.ColaboradoresPorCargoAsync(int.MaxValue, ct)).ToDictionary(x => x.Id, x => x.Quantidade);
        return (await _cargos.ListarAtivosAsync(ct))
            .Where(c => c.Publicado && !Dominio.Regras.RegrasAcoes.EstaEmTrilha(c.Id, trilhas))
            .Select(c => new CargoSemTrilha(c.Id, c.Titulo, c.Area, c.Familia, porCargo.GetValueOrDefault(c.Id)))
            .OrderBy(c => c.Titulo)
            .ToList();
    }
}
