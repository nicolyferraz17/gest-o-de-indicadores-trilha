using Microsoft.AspNetCore.Mvc.RazorPages;
using TrilhasCarreira.Dominio.Entidades;
using TrilhasCarreira.Dominio.Repositorios;

namespace TrilhasCarreira.Web.Pages.Revisoes;

public class IndexModel : PageModel
{
    private readonly IRevisaoRepository _revisoes;
    public IndexModel(IRevisaoRepository revisoes) => _revisoes = revisoes;

    public List<RevisaoCargo> Aguardando { get; private set; } = new();
    public List<RevisaoCargo> Rascunhos { get; private set; } = new();

    public async Task OnGetAsync(CancellationToken ct)
    {
        var todas = await _revisoes.ListarEmAndamentoAsync(ct);
        Aguardando = todas.Where(r => r.Status == StatusRevisao.AguardandoAprovacao).ToList();
        Rascunhos = todas.Where(r => r.Status == StatusRevisao.Rascunho).ToList();
    }
}
