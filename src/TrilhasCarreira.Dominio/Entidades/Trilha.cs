namespace TrilhasCarreira.Dominio.Entidades;

/// <summary>Trilha de carreira: sequência ordenada de cargos, mantida na aba "Cadastre uma trilha".</summary>
public class Trilha
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Area { get; set; }
    public string? Descricao { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTime CriadoEm { get; set; }
    public DateTime AtualizadoEm { get; set; }

    public List<TrilhaEtapa> Etapas { get; set; } = new();

    public IEnumerable<TrilhaEtapa> EtapasOrdenadas => Etapas.OrderBy(e => e.Ordem);
}

public class TrilhaEtapa
{
    public int Id { get; set; }
    public int TrilhaId { get; set; }
    public int CargoId { get; set; }
    /// <summary>Posição na trilha: 1 é o cargo de entrada.</summary>
    public int Ordem { get; set; }

    public Trilha? Trilha { get; set; }
    public Cargo? Cargo { get; set; }
}
