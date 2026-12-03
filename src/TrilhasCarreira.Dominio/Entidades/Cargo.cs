namespace TrilhasCarreira.Dominio.Entidades;

/// <summary>Ficha do cargo, mantida na aba "Cadastre um cargo".</summary>
public class Cargo
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public bool Lideranca { get; set; }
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
    }

    public DadosCargo ExtrairDados() => new()
    {
        Titulo = Titulo,
        Lideranca = Lideranca,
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
        SalarioBase = SalarioBase
    };

    private static string? Limpar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}

/// <summary>Conteúdo editável de uma ficha de cargo (usado nos formulários e nas revisões).</summary>
public class DadosCargo
{
    public string Titulo { get; set; } = string.Empty;
    public bool Lideranca { get; set; }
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
}
