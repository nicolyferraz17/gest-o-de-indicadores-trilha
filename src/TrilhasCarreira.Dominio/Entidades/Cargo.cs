using System.Text.Json.Serialization;

namespace TrilhasCarreira.Dominio.Entidades;

/// <summary>Ficha do cargo, mantida na aba "Cadastre um cargo".</summary>
public class Cargo
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public bool Lideranca { get; set; }
    /// <summary>Porta de entrada de todas as trilhas (ex.: Jovem Aprendiz, Estagiário): aparece antes da etapa 1 em toda trilha ativa.</summary>
    public bool PortaDeEntrada { get; set; }
    public string? Area { get; set; }
    public string? Setor { get; set; }
    /// <summary>Família de cargos (coluna "Agrupamento" da planilha do RH).</summary>
    public string? Familia { get; set; }
    public string? Cbo { get; set; }

    public string? MissaoDoCargo { get; set; }
    public string? DescricaoSumaria { get; set; }
    public string? AtividadesResponsabilidades { get; set; }
    public string? ProcessosDaArea { get; set; }
    public string? RequisitosTecnicos { get; set; }
    public string? IndicadoresDeResultado { get; set; }
    public string? CriteriosDeSucesso { get; set; }

    /// <summary>Competências exigidas pelo cargo, na ordem de exibição. Sempre pertencem ao cargo.</summary>
    public List<CompetenciaCargo> Competencias { get; set; } = new();

    /// <summary>Salário-base. Visível e editável só pelo RH Admin; nunca exibido ao colaborador (RN06).</summary>
    public decimal? SalarioBase { get; set; }

    /// <summary>
    /// Data da última alteração aprovada pelo RH Admin. Só muda quando uma revisão é aprovada;
    /// rascunhos e revisões em andamento não a alteram.
    /// </summary>
    public DateOnly? DataUltimaAtualizacao { get; set; }

    /// <summary>Falso quando o cargo foi criado e ainda aguarda a primeira aprovação.</summary>
    public bool Publicado { get; set; }

    /// <summary>Exclusão lógica: o cargo sai das telas, mas o histórico fica.</summary>
    public bool Ativo { get; set; } = true;

    public DateTime CriadoEm { get; set; }
    public DateTime AtualizadoEm { get; set; }

    public void AplicarDados(DadosCargo d)
    {
        Titulo = d.Titulo.Trim();
        Lideranca = d.Lideranca;
        PortaDeEntrada = d.PortaDeEntrada;
        Area = Limpar(d.Area);
        Setor = Limpar(d.Setor);
        Familia = Limpar(d.Familia);
        Cbo = Limpar(d.Cbo);
        MissaoDoCargo = Limpar(d.MissaoDoCargo);
        DescricaoSumaria = Limpar(d.DescricaoSumaria);
        AtividadesResponsabilidades = Limpar(d.AtividadesResponsabilidades);
        ProcessosDaArea = Limpar(d.ProcessosDaArea);
        RequisitosTecnicos = Limpar(d.RequisitosTecnicos);
        IndicadoresDeResultado = Limpar(d.IndicadoresDeResultado);
        CriteriosDeSucesso = Limpar(d.CriteriosDeSucesso);
        SalarioBase = d.SalarioBase;
        Competencias = DadosCargo.LimparCompetencias(d.Competencias)
            .Select((nome, i) => new CompetenciaCargo { Nome = nome, Ordem = i + 1 })
            .ToList();
    }

    public DadosCargo ExtrairDados() => new()
    {
        Titulo = Titulo,
        Lideranca = Lideranca,
        PortaDeEntrada = PortaDeEntrada,
        Area = Area,
        Setor = Setor,
        Familia = Familia,
        Cbo = Cbo,
        MissaoDoCargo = MissaoDoCargo,
        DescricaoSumaria = DescricaoSumaria,
        AtividadesResponsabilidades = AtividadesResponsabilidades,
        ProcessosDaArea = ProcessosDaArea,
        RequisitosTecnicos = RequisitosTecnicos,
        IndicadoresDeResultado = IndicadoresDeResultado,
        CriteriosDeSucesso = CriteriosDeSucesso,
        SalarioBase = SalarioBase,
        Competencias = Competencias.OrderBy(c => c.Ordem).Select(c => c.Nome).ToList()
    };

    private static string? Limpar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}

/// <summary>Conteúdo editável de uma ficha de cargo (usado nos formulários e nas revisões).</summary>
public class DadosCargo
{
    public string Titulo { get; set; } = string.Empty;
    public bool Lideranca { get; set; }
    /// <summary>Porta de entrada de todas as trilhas (ex.: Jovem Aprendiz, Estagiário): aparece antes da etapa 1 em toda trilha ativa.</summary>
    public bool PortaDeEntrada { get; set; }
    public string? Area { get; set; }
    public string? Setor { get; set; }
    public string? Familia { get; set; }
    public string? Cbo { get; set; }
    public string? MissaoDoCargo { get; set; }
    public string? DescricaoSumaria { get; set; }
    public string? AtividadesResponsabilidades { get; set; }
    public string? ProcessosDaArea { get; set; }
    public string? RequisitosTecnicos { get; set; }
    public string? IndicadoresDeResultado { get; set; }
    public string? CriteriosDeSucesso { get; set; }
    public decimal? SalarioBase { get; set; }
    public List<string> Competencias { get; set; } = new();

    /// <summary>Competências como texto, uma por linha (usado no formulário).</summary>
    [JsonIgnore]
    public string CompetenciasEmLinhas
    {
        get => string.Join("\n", Competencias);
        set => Competencias = LimparCompetencias((value ?? string.Empty).Split('\n')).ToList();
    }

    /// <summary>Tira marcadores, espaços e pontuação final; ignora linhas vazias e repetidas.</summary>
    public static IEnumerable<string> LimparCompetencias(IEnumerable<string>? itens) =>
        (itens ?? Enumerable.Empty<string>())
            .Select(c => c.Trim().TrimStart('•', '-', '*', '·').Trim().TrimEnd(';', '.', ',').Trim())
            .Where(c => c.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase);
}

/// <summary>Competência (técnica ou comportamental) de um cargo.</summary>
public class CompetenciaCargo
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public int Ordem { get; set; }
}
