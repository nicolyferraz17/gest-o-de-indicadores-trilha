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

public static class Relogio
{
    public static DateOnly Hoje(this TimeProvider relogio) => DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);
}
