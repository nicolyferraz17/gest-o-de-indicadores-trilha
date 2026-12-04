namespace TrilhasCarreira.Dominio.Entidades;

/// <summary>Ficha do cargo (cadastrada em outro módulo; aqui só é lida pelos indicadores).</summary>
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
}

/// <summary>Competência (técnica ou comportamental) de um cargo.</summary>
public class CompetenciaCargo
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public int Ordem { get; set; }
}
