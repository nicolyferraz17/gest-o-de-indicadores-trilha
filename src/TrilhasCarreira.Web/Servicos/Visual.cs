using TrilhasCarreira.Dominio.Entidades;
using TrilhasCarreira.Dominio.Regras;

namespace TrilhasCarreira.Web.Servicos;

/// <summary>Textos e classes CSS usados pelas telas.</summary>
public static class Visual
{
    public static string Css(this TagAcao tag) => tag switch
    {
        TagAcao.SemTrilha => "tag tag-info",
        TagAcao.CadastroIncompleto => "tag tag-alerta",
        TagAcao.Desatualizado => "tag tag-perigo",
        _ => "tag"
    };

    public static string Texto(this StatusRevisao status) => status switch
    {
        StatusRevisao.Rascunho => "Rascunho",
        StatusRevisao.AguardandoAprovacao => "Aguardando aprovação",
        StatusRevisao.Aprovada => "Aprovada",
        StatusRevisao.Reprovada => "Reprovada",
        _ => status.ToString()
    };

    public static string Texto(this OrigemRevisao origem) => origem switch
    {
        OrigemRevisao.NovoCargo => "Cargo novo",
        OrigemRevisao.Cadastro => "Cadastre um cargo",
        OrigemRevisao.AcoesNecessarias => "Ações necessárias",
        _ => origem.ToString()
    };

    public static string Data(DateOnly? data) => data?.ToString("dd/MM/yyyy") ?? "Sem data registrada";

    /// <summary>Largura da barra em %, proporcional ao maior valor.</summary>
    public static string Largura(int valor, int maximo) =>
        maximo <= 0 ? "0%" : $"{Math.Max(2, (int)Math.Round(valor * 100.0 / maximo))}%";
}
