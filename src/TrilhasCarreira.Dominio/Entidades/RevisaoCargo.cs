namespace TrilhasCarreira.Dominio.Entidades;

public enum StatusRevisao
{
    Rascunho,
    AguardandoAprovacao,
    Aprovada,
    Reprovada
}

public enum OrigemRevisao
{
    /// <summary>Cargo novo, criado na aba "Cadastre um cargo".</summary>
    NovoCargo,
    /// <summary>Alteração feita na aba "Cadastre um cargo".</summary>
    Cadastro,
    /// <summary>Alteração feita pelo pop-up da tela "Ações necessárias".</summary>
    AcoesNecessarias
}

/// <summary>
/// Alteração proposta numa ficha. A ficha publicada só muda quando o RH Admin aprova (RN04).
/// Fluxo: rascunho → aguardando aprovação → aprovada ou reprovada.
/// A etapa de validação do gestor entra quando o perfil Gestor existir.
/// </summary>
public class RevisaoCargo
{
    public int Id { get; set; }
    public int CargoId { get; set; }
    public StatusRevisao Status { get; set; }
    public OrigemRevisao Origem { get; set; }
    public DadosCargo Dados { get; set; } = new();
    public string CriadaPor { get; set; } = string.Empty;
    public DateTime CriadaEm { get; set; }
    public DateTime AtualizadaEm { get; set; }
    public string? DecididaPor { get; set; }
    public DateTime? DecididaEm { get; set; }
    public string? Motivo { get; set; }

    public Cargo? Cargo { get; set; }

    public bool EmAndamento => Status is StatusRevisao.Rascunho or StatusRevisao.AguardandoAprovacao;
}
