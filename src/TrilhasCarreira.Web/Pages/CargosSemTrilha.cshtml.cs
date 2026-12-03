using Microsoft.AspNetCore.Mvc.RazorPages;
using TrilhasCarreira.Web.Servicos;

namespace TrilhasCarreira.Web.Pages;

public class CargosSemTrilhaModel : PageModel
{
    private readonly IndicadoresService _servico;
    public CargosSemTrilhaModel(IndicadoresService servico) => _servico = servico;

    public List<CargoSemTrilha> Cargos { get; private set; } = new();

    public async Task OnGetAsync(CancellationToken ct) => Cargos = await _servico.CargosSemTrilhaAsync(ct);
}
