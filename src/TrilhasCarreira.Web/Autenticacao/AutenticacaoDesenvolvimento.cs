using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace TrilhasCarreira.Web.Autenticacao;

public static class Perfis
{
    public const string RhAdmin = "RhAdmin";
}

/// <summary>
/// SOMENTE PARA DESENVOLVIMENTO: entra todo acesso como um usuário RH Admin fixo.
/// Em produção, troque pelo SSO corporativo (Azure AD / Entra ID) — ver README.
/// </summary>
public class AutenticacaoDesenvolvimentoHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Esquema = "Desenvolvimento";
    private readonly IConfiguration _config;

    public AutenticacaoDesenvolvimentoHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder, IConfiguration config) : base(options, logger, encoder)
    {
        _config = config;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var nome = _config["Autenticacao:UsuarioDesenvolvimento"] ?? "rh.admin@desenvolvimento.local";
        var identidade = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, nome),
            new Claim(ClaimTypes.Role, Perfis.RhAdmin)
        }, Esquema);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidade), Esquema)));
    }
}
