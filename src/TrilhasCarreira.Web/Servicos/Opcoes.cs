using System.Security.Claims;

namespace TrilhasCarreira.Web.Servicos;

/// <summary>Seção "RegrasAcoes" do appsettings.json.</summary>
public class RegrasAcoesOptions
{
    public const string Secao = "RegrasAcoes";
    /// <summary>Meses sem atualização aprovada para o cargo virar "Desatualizado" (RN05).</summary>
    public int MesesParaDesatualizado { get; set; } = 12;
}

/// <summary>Seção "Indicadores" do appsettings.json.</summary>
public class IndicadoresOptions
{
    public const string Secao = "Indicadores";
    /// <summary>Janela, em dias, do "Cargos mais vistos".</summary>
    public int DiasCargosMaisVistos { get; set; } = 90;
}

/// <summary>Resultado de uma operação: sucesso ou lista de erros para mostrar na tela.</summary>
public record Resultado(bool Sucesso, IReadOnlyList<string> Erros, IReadOnlyList<string> Avisos)
{
    public static Resultado Ok(IReadOnlyList<string>? avisos = null) => new(true, Array.Empty<string>(), avisos ?? Array.Empty<string>());
    public static Resultado Falha(params string[] erros) => new(false, erros, Array.Empty<string>());
    public static Resultado Falha(IReadOnlyList<string> erros) => new(false, erros, Array.Empty<string>());
}

public static class Usuario
{
    public static string Nome(ClaimsPrincipal? usuario) =>
        usuario?.Identity?.Name ?? "desconhecido";
}

public static class Relogio
{
    public static DateOnly Hoje(this TimeProvider relogio) => DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);
}
