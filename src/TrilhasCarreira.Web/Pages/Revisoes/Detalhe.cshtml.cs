using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TrilhasCarreira.Dominio.Entidades;
using TrilhasCarreira.Dominio.Repositorios;
using TrilhasCarreira.Web.Servicos;

namespace TrilhasCarreira.Web.Pages.Revisoes;

public class DetalheModel : PageModel
{
    private readonly IRevisaoRepository _revisoes;
    private readonly ICargoRepository _cargos;
    private readonly CargoService _servico;

    public DetalheModel(IRevisaoRepository revisoes, ICargoRepository cargos, CargoService servico)
    {
        _revisoes = revisoes;
        _cargos = cargos;
        _servico = servico;
    }

    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    [BindProperty] public string? Motivo { get; set; }

    public RevisaoCargo Revisao { get; private set; } = default!;
    public Cargo? Cargo { get; private set; }
    public List<(string Campo, string? Atual, string? Proposto)> Diferencas { get; private set; } = new();
    public List<string> Erros { get; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken ct) =>
        await CarregarAsync(ct) ? Page() : NotFound();

    public async Task<IActionResult> OnPostAprovarAsync(CancellationToken ct)
    {
        var res = await _servico.AprovarAsync(Id, Usuario.Nome(User), ct);
        return await Concluir(res, "Revisão aprovada. A ficha foi publicada.", ct);
    }

    public async Task<IActionResult> OnPostReprovarAsync(CancellationToken ct)
    {
        var res = await _servico.ReprovarAsync(Id, Motivo, Usuario.Nome(User), ct);
        return await Concluir(res, "Revisão reprovada. A ficha publicada não mudou.", ct);
    }

    private async Task<IActionResult> Concluir(Resultado res, string mensagem, CancellationToken ct)
    {
        if (res.Sucesso)
        {
            TempData["Mensagem"] = mensagem;
            return RedirectToPage("Index");
        }
        Erros.AddRange(res.Erros);
        return await CarregarAsync(ct) ? Page() : NotFound();
    }

    private async Task<bool> CarregarAsync(CancellationToken ct)
    {
        var revisao = await _revisoes.ObterAsync(Id, ct);
        if (revisao is null) return false;
        Revisao = revisao;
        Cargo = await _cargos.ObterAsync(revisao.CargoId, ct);
        if (Cargo is not null)
            Diferencas = Cargo.Publicado
                ? CargoService.Diferencas(Cargo, revisao.Dados)
                : CargoService.Diferencas(new Cargo(), revisao.Dados);
        return true;
    }
}
