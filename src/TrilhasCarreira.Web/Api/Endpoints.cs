using TrilhasCarreira.Dominio.Entidades;
using TrilhasCarreira.Dominio.Regras;
using TrilhasCarreira.Dominio.Repositorios;
using TrilhasCarreira.Web.Autenticacao;
using TrilhasCarreira.Web.Servicos;

namespace TrilhasCarreira.Web.Api;

/// <summary>
/// API REST do perfil RH. As telas Razor usam os mesmos serviços; a API serve a integrações
/// ou a um front-end separado. Todas as rotas exigem o perfil RH Admin.
/// </summary>
public static class Endpoints
{
    public record TrilhaEntrada(string Nome, string? Area, string? Descricao, List<int> CargosEmOrdem);
    public record ReprovacaoEntrada(string Motivo);

    public static IEndpointRouteBuilder MapApiRh(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").RequireAuthorization(Perfis.RhAdmin);

        // Indicadores
        api.MapGet("/indicadores", async (IndicadoresService s, CancellationToken ct) => Results.Ok(await s.MontarAsync(ct)));
        api.MapGet("/indicadores/cargos-sem-trilha", async (IndicadoresService s, CancellationToken ct) => Results.Ok(await s.CargosSemTrilhaAsync(ct)));

        // Ações necessárias
        api.MapGet("/acoes-necessarias", async (TagAcao? tag, int? pagina, int? itensPorPagina, AcoesNecessariasService s, CancellationToken ct) =>
            Results.Ok(await s.ListarAsync(tag, pagina ?? 1, Math.Clamp(itensPorPagina ?? 10, 1, 100), ct)));
        api.MapGet("/acoes-necessarias/resumo", async (AcoesNecessariasService s, CancellationToken ct) => Results.Ok(await s.ResumoAsync(ct)));

        // Cargos
        api.MapGet("/cargos", async (string? busca, int? pagina, int? itensPorPagina, ICargoRepository r, CancellationToken ct) =>
        {
            var tamanho = Math.Clamp(itensPorPagina ?? 20, 1, 100);
            var (itens, total) = await r.PesquisarAsync(busca, Math.Max(1, pagina ?? 1), tamanho, ct);
            return Results.Ok(new { total, itens });
        });
        api.MapGet("/cargos/{id:int}", async (int id, ICargoRepository r, CancellationToken ct) =>
            await r.ObterAsync(id, ct) is { } c ? Results.Ok(c) : Results.NotFound());
        api.MapPost("/cargos", async (DadosCargo dados, bool? enviar, CargoService s, HttpContext http, CancellationToken ct) =>
        {
            var (res, id) = await s.CriarAsync(dados, enviar ?? false, Usuario.Nome(http.User), ct);
            return res.Sucesso ? Results.Created($"/api/cargos/{id}", new { id }) : Results.BadRequest(new { erros = res.Erros });
        });
        api.MapPut("/cargos/{id:int}/revisao", async (int id, DadosCargo dados, bool? enviar, CargoService s, HttpContext http, CancellationToken ct) =>
        {
            var res = await s.SalvarRevisaoAsync(id, dados, enviar ?? false, OrigemRevisao.Cadastro, Usuario.Nome(http.User), ct);
            return res.Sucesso ? Results.NoContent() : Results.BadRequest(new { erros = res.Erros });
        });
        api.MapDelete("/cargos/{id:int}", async (int id, CargoService s, HttpContext http, CancellationToken ct) =>
        {
            var res = await s.ExcluirAsync(id, Usuario.Nome(http.User), ct);
            return res.Sucesso ? Results.NoContent() : Results.BadRequest(new { erros = res.Erros });
        });

        // Revisões
        api.MapGet("/revisoes", async (IRevisaoRepository r, CancellationToken ct) =>
            Results.Ok((await r.ListarEmAndamentoAsync(ct)).Select(x => new
            {
                x.Id, x.CargoId, Cargo = x.Cargo?.Titulo, Status = x.Status.ToString(), Origem = x.Origem.ToString(),
                x.CriadaPor, x.AtualizadaEm
            })));
        api.MapGet("/revisoes/{id:int}", async (int id, IRevisaoRepository revisoes, ICargoRepository cargos, CancellationToken ct) =>
        {
            var revisao = await revisoes.ObterAsync(id, ct);
            if (revisao is null) return Results.NotFound();
            var cargo = await cargos.ObterAsync(revisao.CargoId, ct);
            var diferencas = cargo is null
                ? new List<(string Campo, string? Atual, string? Proposto)>()
                : CargoService.Diferencas(cargo.Publicado ? cargo : new Cargo(), revisao.Dados);
            return Results.Ok(new
            {
                revisao.Id, revisao.CargoId, Cargo = cargo?.Titulo, CargoPublicado = cargo?.Publicado ?? false,
                Status = revisao.Status.ToString(), Origem = revisao.Origem.ToString(),
                revisao.Dados, revisao.CriadaPor, revisao.CriadaEm, revisao.AtualizadaEm,
                revisao.DecididaPor, revisao.DecididaEm, revisao.Motivo,
                Diferencas = diferencas.Select(d => new { d.Campo, d.Atual, d.Proposto })
            });
        });
        api.MapPost("/revisoes/{id:int}/aprovar", async (int id, CargoService s, HttpContext http, CancellationToken ct) =>
        {
            var res = await s.AprovarAsync(id, Usuario.Nome(http.User), ct);
            return res.Sucesso ? Results.NoContent() : Results.BadRequest(new { erros = res.Erros });
        });
        api.MapPost("/revisoes/{id:int}/reprovar", async (int id, ReprovacaoEntrada e, CargoService s, HttpContext http, CancellationToken ct) =>
        {
            var res = await s.ReprovarAsync(id, e.Motivo, Usuario.Nome(http.User), ct);
            return res.Sucesso ? Results.NoContent() : Results.BadRequest(new { erros = res.Erros });
        });

        // Trilhas
        api.MapGet("/trilhas", async (string? busca, TrilhaService s, CancellationToken ct) => Results.Ok(await s.ListarAsync(busca, ct)));
        api.MapGet("/trilhas/{id:int}", async (int id, ITrilhaRepository r, CancellationToken ct) =>
            await r.ObterAsync(id, ct) is { Ativo: true } t
                ? Results.Ok(new
                {
                    t.Id, t.Nome, t.Area, t.Descricao, t.AtualizadoEm,
                    Etapas = t.EtapasOrdenadas.Select(e => new { e.CargoId, e.Ordem, Cargo = e.Cargo?.Titulo, e.Cargo?.SalarioBase })
                })
                : Results.NotFound());
        api.MapPost("/trilhas", async (TrilhaEntrada e, TrilhaService s, CancellationToken ct) =>
        {
            var (res, id) = await s.SalvarAsync(null, e.Nome, e.Area, e.Descricao, e.CargosEmOrdem, ct);
            return res.Sucesso ? Results.Created($"/api/trilhas/{id}", new { id, avisos = res.Avisos }) : Results.BadRequest(new { erros = res.Erros });
        });
        api.MapPut("/trilhas/{id:int}", async (int id, TrilhaEntrada e, ITrilhaRepository r, TrilhaService s, CancellationToken ct) =>
        {
            if (await r.ObterAsync(id, ct) is null) return Results.NotFound();
            var (res, _) = await s.SalvarAsync(id, e.Nome, e.Area, e.Descricao, e.CargosEmOrdem, ct);
            return res.Sucesso ? Results.Ok(new { avisos = res.Avisos }) : Results.BadRequest(new { erros = res.Erros });
        });
        api.MapDelete("/trilhas/{id:int}", async (int id, TrilhaService s, CancellationToken ct) =>
        {
            var res = await s.ExcluirAsync(id, ct);
            return res.Sucesso ? Results.NoContent() : Results.NotFound();
        });

        return app;
    }
}
