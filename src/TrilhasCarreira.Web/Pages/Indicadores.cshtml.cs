using Microsoft.AspNetCore.Mvc.RazorPages;
using TrilhasCarreira.Web.Servicos;

namespace TrilhasCarreira.Web.Pages;

public class IndicadoresModel : PageModel
{
    private readonly IndicadoresService _servico;
    public IndicadoresModel(IndicadoresService servico) => _servico = servico;

    public PainelIndicadores Painel { get; private set; } = default!;

    public async Task OnGetAsync(CancellationToken ct) => Painel = await _servico.MontarAsync(ct);
}
