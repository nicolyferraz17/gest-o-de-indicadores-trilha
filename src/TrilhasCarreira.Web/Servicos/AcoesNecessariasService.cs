using Microsoft.Extensions.Options;
using TrilhasCarreira.Dominio.Entidades;
using TrilhasCarreira.Dominio.Regras;
using TrilhasCarreira.Dominio.Repositorios;

namespace TrilhasCarreira.Web.Servicos;

public record ItemAcao(
    int CargoId,
    string Cargo,
    string? Area,
    DateOnly? DataUltimaAtualizacao,
    IReadOnlyList<TagAcao> Tags,
    IReadOnlyList<string> CamposFaltantes,
    StatusRevisao? RevisaoEmAndamento);

public record ResumoAcoes(int TotalCargos, int SemTrilha, int CadastroIncompleto, int Desatualizado)
{
    public int Contagem(TagAcao? tag) => tag switch
    {
        null => TotalCargos,
        TagAcao.SemTrilha => SemTrilha,
        TagAcao.CadastroIncompleto => CadastroIncompleto,
        TagAcao.Desatualizado => Desatualizado,
        _ => 0
    };
}

public record PaginaAcoes(IReadOnlyList<ItemAcao> Itens, int Pagina, int TotalPaginas, int TotalFiltrado, ResumoAcoes Resumo);

/// <summary>Monta a tela "Ações necessárias" e o cartão do painel de Indicadores.</summary>
public class AcoesNecessariasService
{
    private readonly ICargoRepository _cargos;
    private readonly ITrilhaRepository _trilhas;
    private readonly IRevisaoRepository _revisoes;
    private readonly TimeProvider _relogio;
    private readonly RegrasAcoesOptions _opcoes;

    public AcoesNecessariasService(ICargoRepository cargos, ITrilhaRepository trilhas, IRevisaoRepository revisoes,
        TimeProvider relogio, IOptions<RegrasAcoesOptions> opcoes)
    {
        _cargos = cargos;
        _trilhas = trilhas;
        _revisoes = revisoes;
        _relogio = relogio;
        _opcoes = opcoes.Value;
    }

    public async Task<PaginaAcoes> ListarAsync(TagAcao? filtro, int pagina, int itensPorPagina = 10, CancellationToken ct = default)
    {
        var avaliados = await AvaliarTodosAsync(ct);
        var resumo = Resumir(avaliados);

        var pendentes = avaliados
            .Where(a => a.Tags.Count > 0)
            .Where(a => filtro is null || a.Tags.Contains(filtro.Value))
            .OrderByDescending(a => a.Tags.Count)
            .ThenBy(a => a.DataUltimaAtualizacao ?? DateOnly.MinValue)
            .ThenBy(a => a.Cargo)
            .ToList();

        var totalPaginas = Math.Max(1, (int)Math.Ceiling(pendentes.Count / (double)itensPorPagina));
        pagina = Math.Clamp(pagina, 1, totalPaginas);
        var itens = pendentes.Skip((pagina - 1) * itensPorPagina).Take(itensPorPagina).ToList();
        return new PaginaAcoes(itens, pagina, totalPaginas, pendentes.Count, resumo);
    }

    public async Task<ResumoAcoes> ResumoAsync(CancellationToken ct = default) => Resumir(await AvaliarTodosAsync(ct));

    public async Task<AvaliacaoCargo?> AvaliarAsync(int cargoId, CancellationToken ct = default)
    {
        var cargo = await _cargos.ObterAsync(cargoId, ct);
        if (cargo is null) return null;
        var trilhas = await _trilhas.ListarAtivasAsync(ct);
        return RegrasAcoes.Avaliar(cargo, trilhas, _relogio.Hoje(), _opcoes.MesesParaDesatualizado);
    }

    private async Task<List<ItemAcao>> AvaliarTodosAsync(CancellationToken ct)
    {
        var hoje = _relogio.Hoje();
        var cargos = await _cargos.ListarAtivosAsync(ct);
        var trilhas = await _trilhas.ListarAtivasAsync(ct);
        var revisoes = (await _revisoes.ListarEmAndamentoAsync(ct)).ToDictionary(r => r.CargoId, r => r.Status);

        return cargos
            // Cargo novo, ainda sem a primeira aprovação, aparece na tela de revisões, não aqui.
            .Where(c => c.Publicado)
            .Select(c =>
            {
                var a = RegrasAcoes.Avaliar(c, trilhas, hoje, _opcoes.MesesParaDesatualizado);
                return new ItemAcao(c.Id, c.Titulo, c.Area, c.DataUltimaAtualizacao, a.Tags, a.CamposFaltantes,
                    revisoes.TryGetValue(c.Id, out var s) ? s : null);
            })
            .ToList();
    }

    private static ResumoAcoes Resumir(List<ItemAcao> itens) => new(
        itens.Count(i => i.Tags.Count > 0),
        itens.Count(i => i.Tags.Contains(TagAcao.SemTrilha)),
        itens.Count(i => i.Tags.Contains(TagAcao.CadastroIncompleto)),
        itens.Count(i => i.Tags.Contains(TagAcao.Desatualizado)));
}
