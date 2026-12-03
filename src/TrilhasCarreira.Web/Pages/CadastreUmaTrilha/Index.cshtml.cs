using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TrilhasCarreira.Web.Servicos;

namespace TrilhasCarreira.Web.Pages.CadastreUmaTrilha;

public class IndexModel : PageModel
{
    private readonly TrilhaService _servico;
    public IndexModel(TrilhaService servico) => _servico = servico;

    [BindProperty(SupportsGet = true)] public string? Busca { get; set; }
    public List<ItemTrilha> Trilhas { get; private set; } = new();

    public async Task OnGetAsync(CancellationToken ct) => Trilhas = await _servico.ListarAsync(Busca, ct);

    public async Task<IActionResult> OnPostExcluirAsync(int id, CancellationToken ct)
    {
        var res = await _servico.ExcluirAsync(id, ct);
        TempData["Mensagem"] = res.Sucesso ? "Trilha excluída." : string.Join(" ", res.Erros);
        return RedirectToPage(new { Busca });
    }
}
