using TrilhasCarreira.Dominio.Entidades;

namespace TrilhasCarreira.Dominio.Regras;

/// <summary>Tags de ação necessária mostradas ao RH.</summary>
public enum TagAcao
{
    /// <summary>Cargo sem trilha vinculada: o cargo está cadastrado, mas não aparece em nenhuma trilha ativa (pendência de construção de trilha).</summary>
    SemTrilha,
    /// <summary>Falta área, setor, CBO, competências ou algum campo da ficha.</summary>
    CadastroIncompleto,
    /// <summary>Última atualização aprovada há mais de N meses (RN05) ou sem data.</summary>
    Desatualizado
}

public record AvaliacaoCargo(Cargo Cargo, IReadOnlyList<TagAcao> Tags, IReadOnlyList<string> CamposFaltantes);

/// <summary>Regras puras (sem banco) que decidem as tags de cada cargo.</summary>
public static class RegrasAcoes
{
    public static AvaliacaoCargo Avaliar(Cargo cargo, IReadOnlyCollection<Trilha> trilhas, DateOnly hoje, int mesesParaDesatualizado)
    {
        var tags = new List<TagAcao>();

        if (!EstaEmTrilha(cargo, trilhas))
            tags.Add(TagAcao.SemTrilha);

        var faltantes = CamposFaltantes(cargo);
        if (faltantes.Count > 0)
            tags.Add(TagAcao.CadastroIncompleto);

        if (EstaDesatualizado(cargo.DataUltimaAtualizacao, hoje, mesesParaDesatualizado))
            tags.Add(TagAcao.Desatualizado);

        return new AvaliacaoCargo(cargo, tags, faltantes);
    }

    /// <summary>
    /// O cargo aparece em pelo menos uma trilha ativa. Cargo marcado como porta de entrada
    /// (Jovem Aprendiz, Estagiário) faz parte de toda trilha ativa sem estar nas etapas.
    /// </summary>
    public static bool EstaEmTrilha(Cargo cargo, IReadOnlyCollection<Trilha> trilhas) =>
        cargo.PortaDeEntrada
            ? trilhas.Any(t => t.Ativo)
            : trilhas.Any(t => t.Ativo && t.Etapas.Any(e => e.CargoId == cargo.Id));

    /// <summary>Sem data registrada também conta como desatualizado.</summary>
    public static bool EstaDesatualizado(DateOnly? data, DateOnly hoje, int meses) =>
        data is null || data.Value.AddMonths(meses) < hoje;

    public static List<string> CamposFaltantes(Cargo c)
    {
        var campos = new (string Nome, string? Valor)[]
        {
            ("Área", c.Area),
            ("Setor", c.Setor),
            ("CBO", c.Cbo),
            ("Missão do cargo", c.MissaoDoCargo),
            ("Descrição sumária", c.DescricaoSumaria),
            ("Atividades e responsabilidades", c.AtividadesResponsabilidades),
            ("Processos da área", c.ProcessosDaArea),
            ("Requisitos técnicos", c.RequisitosTecnicos),
            ("Indicadores de resultado", c.IndicadoresDeResultado),
            ("Critérios de sucesso", c.CriteriosDeSucesso)
        };
        var faltantes = campos.Where(x => string.IsNullOrWhiteSpace(x.Valor)).Select(x => x.Nome).ToList();
        if (c.Competencias.Count == 0) faltantes.Add("Competências");
        return faltantes;
    }

    public static string Rotulo(this TagAcao tag) => tag switch
    {
        TagAcao.SemTrilha => "Cargo sem trilha vinculada",
        TagAcao.CadastroIncompleto => "Cadastro incompleto",
        TagAcao.Desatualizado => "Desatualizado",
        _ => tag.ToString()
    };
}
