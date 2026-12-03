using TrilhasCarreira.Dominio.Entidades;

namespace TrilhasCarreira.Dominio.Regras;

/// <summary>Validações de uma trilha antes de salvar.</summary>
public static class RegrasTrilha
{
    /// <summary>Erros que impedem salvar.</summary>
    public static List<string> Erros(string nome, IReadOnlyList<int> cargosEmOrdem)
    {
        var erros = new List<string>();
        if (string.IsNullOrWhiteSpace(nome))
            erros.Add("Informe o nome da trilha.");
        if (cargosEmOrdem.Count < 2)
            erros.Add("A trilha precisa de pelo menos dois cargos.");
        var repetidos = cargosEmOrdem.GroupBy(id => id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (repetidos.Count > 0)
            erros.Add("Um mesmo cargo não pode aparecer duas vezes na trilha.");
        return erros;
    }

    /// <summary>
    /// Avisos da regra salarial (RN06): o colaborador só vê o próximo passo se o salário-base
    /// do destino for igual ou maior que o da origem. Não impede salvar, mas a etapa não aparecerá.
    /// </summary>
    public static List<string> AvisosSalariais(IReadOnlyList<Cargo> cargosEmOrdem)
    {
        var avisos = new List<string>();
        for (var i = 1; i < cargosEmOrdem.Count; i++)
        {
            var origem = cargosEmOrdem[i - 1];
            var destino = cargosEmOrdem[i];
            if (origem.SalarioBase is null || destino.SalarioBase is null)
            {
                avisos.Add($"Sem salário-base para comparar {origem.Titulo} → {destino.Titulo}. Cadastre o salário-base dos dois cargos.");
            }
            else if (destino.SalarioBase < origem.SalarioBase)
            {
                avisos.Add($"{destino.Titulo} tem salário-base menor que {origem.Titulo}. Esse passo não aparecerá para o colaborador.");
            }
        }
        return avisos;
    }
}
