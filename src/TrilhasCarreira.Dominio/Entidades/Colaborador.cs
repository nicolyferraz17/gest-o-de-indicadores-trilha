namespace TrilhasCarreira.Dominio.Entidades;

/// <summary>
/// Colaborador. Nome, e-mail e cargo atual chegam pela integração com a folha (RNF06);
/// só o mínimo necessário é guardado (LGPD).
/// </summary>
public class Colaborador
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int? CargoAtualId { get; set; }
    public bool Ativo { get; set; } = true;

    public Cargo? CargoAtual { get; set; }
}

/// <summary>Colaborador cadastrado numa trilha (interesse em seguir aquele caminho).</summary>
public class InscricaoTrilha
{
    public int Id { get; set; }
    public int ColaboradorId { get; set; }
    public int TrilhaId { get; set; }
    public DateTime CriadaEm { get; set; }
}

/// <summary>Cargo marcado como destino de interesse pelo colaborador.</summary>
public class Favorito
{
    public int Id { get; set; }
    public int ColaboradorId { get; set; }
    public int CargoId { get; set; }
    public DateTime CriadoEm { get; set; }
}

/// <summary>Registro de que uma ficha de cargo foi aberta (base do "Cargos mais vistos").</summary>
public class VisualizacaoCargo
{
    public long Id { get; set; }
    public int? ColaboradorId { get; set; }
    public int CargoId { get; set; }
    public DateTime Data { get; set; }
}
