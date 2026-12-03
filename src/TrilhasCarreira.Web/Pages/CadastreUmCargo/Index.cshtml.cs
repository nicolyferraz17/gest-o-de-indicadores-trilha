using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TrilhasCarreira.Dominio.Entidades;
using TrilhasCarreira.Dominio.Repositorios;
using TrilhasCarreira.Web.Servicos;

namespace TrilhasCarreira.Web.Pages.CadastreUmCargo;

public class IndexModel : PageModel
{
    private const int ItensPorPagina = 15;
    private readonly ICargoRepository _cargos;
    private readonly IRevisaoRepository _revisoes;
    private readonly CargoService _servico;

    public IndexModel(ICargoRepository cargos, IRevisaoRepository revisoes, CargoService servico)
    {
        _cargos = cargos;
        _revisoes = revisoes;
        _servico = servico;
    }

    [BindProperty(SupportsGet = true)] public string? Busca { get; set; }
    [BindProperty(SupportsGet = true)] public int Pagina { get; set; } = 1;

    public List<Cargo> Cargos { get; private set; } = new();
    public int Total { get; private set; }
    public int TotalPaginas { get; private set; }
    public Dictionary<int, StatusRevisao> Revisoes { get; private set; } = new();
    public List<string> Erros { get; } = new();

    public async Task OnGetAsync(CancellationToken ct) => await CarregarAsync(ct);

    public async Task<IActionResult> OnPostExcluirAsync(int id, CancellationToken ct)
    {
        var res = await _servico.ExcluirAsync(id, Usuario.Nome(User), ct);
        if (!res.Sucesso)
        {
            Erros.AddRange(res.Erros);
            await CarregarAsync(ct);
            return Page();
        }
        TempData["Mensagem"] = "Cargo excluído. O histórico continua guardado.";
        return RedirectToPage(new { Busca, Pagina });
    }

    private async Task CarregarAsync(CancellationToken ct)
    {
        Pagina = Math.Max(1, Pagina);
        (Cargos, Total) = await _cargos.PesquisarAsync(Busca, Pagina, ItensPorPagina, ct);
        TotalPaginas = Math.Max(1, (int)Math.Ceiling(Total / (double)ItensPorPagina));
        Revisoes = (await _revisoes.ListarEmAndamentoAsync(ct)).ToDictionary(r => r.CargoId, r => r.Status);
    }
}
