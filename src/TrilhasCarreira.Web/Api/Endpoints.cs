using TrilhasCarreira.Web.Autenticacao;
using TrilhasCarreira.Web.Servicos;

namespace TrilhasCarreira.Web.Api;

/// <summary>
/// API do painel de Indicadores (perfil RH). Consumida pelo front-end Angular.
/// Todas as rotas exigem o perfil RH Admin.
/// </summary>
public static class Endpoints
{
    public static IEndpointRouteBuilder MapApiIndicadores(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").RequireAuthorization(Perfis.RhAdmin);

        api.MapGet("/indicadores", async (IndicadoresService s, CancellationToken ct) => Results.Ok(await s.MontarAsync(ct)));

        return app;
    }
}
