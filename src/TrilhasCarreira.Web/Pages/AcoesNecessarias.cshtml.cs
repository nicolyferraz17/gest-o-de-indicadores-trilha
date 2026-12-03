using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TrilhasCarreira.Dominio.Regras;
using TrilhasCarreira.Web.Servicos;

namespace TrilhasCarreira.Web.Pages;

public class AcoesNecessariasModel : PageModel
{
    private readonly AcoesNecessariasService _acoes;
    public AcoesNecessariasModel(AcoesNecessariasService acoes) => _acoes = acoes;

    [BindProperty(SupportsGet = true)] public TagAcao? Tag { get; set; }
    [BindProperty(SupportsGet = true)] public int Pagina { get; set; } = 1;

    public PaginaAcoes Resultado { get; private set; } = default!;

    public async Task OnGetAsync(CancellationToken ct) =>
        Resultado = await _acoes.ListarAsync(Tag, Pagina, 10, ct);
}
