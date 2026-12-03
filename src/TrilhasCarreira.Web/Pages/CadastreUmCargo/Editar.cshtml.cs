using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TrilhasCarreira.Dominio.Entidades;
using TrilhasCarreira.Dominio.Regras;
using TrilhasCarreira.Dominio.Repositorios;
using TrilhasCarreira.Web.Servicos;

namespace TrilhasCarreira.Web.Pages.CadastreUmCargo;

public class EditarModel : PageModel
{
    private readonly ICargoRepository _cargos;
    private readonly IRevisaoRepository _revisoes;
    private readonly CargoService _servico;
    private readonly AcoesNecessariasService _acoes;

    public EditarModel(ICargoRepository cargos, IRevisaoRepository revisoes, CargoService servico, AcoesNecessariasService acoes)
    {
        _cargos = cargos;
        _revisoes = revisoes;
        _servico = servico;
        _acoes = acoes;
    }

    /// <summary>Vazio = cargo novo.</summary>
    [BindProperty(SupportsGet = true)] public int? Id { get; set; }
    [BindProperty] public DadosCargo Dados { get; set; } = new();
    /// <summary>"acoes" quando a pessoa veio do botão "Revisar cargo" de Ações necessárias.</summary>
    [BindProperty(SupportsGet = true)] public string? Origem { get; set; }
    [BindProperty(SupportsGet = true)] public TagAcao? Tag { get; set; }
    [BindProperty(SupportsGet = true)] public int? Pagina { get; set; }

    public bool VeioDeAcoes => Origem == "acoes";
    public IReadOnlyList<TagAcao> Tags { get; private set; } = Array.Empty<TagAcao>();

    public Cargo? Cargo { get; private set; }
    public RevisaoCargo? RevisaoEmAndamento { get; private set; }
    public List<string> Erros { get; } = new();
    public bool Novo => Id is null;

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await CarregarAsync(ct)) return NotFound();
        if (Cargo is not null) Dados = RevisaoEmAndamento?.Dados ?? Cargo.ExtrairDados();
        return Page();
    }

    public Task<IActionResult> OnPostSalvarRascunhoAsync(CancellationToken ct) => SalvarAsync(false, ct);
    public Task<IActionResult> OnPostEnviarAprovacaoAsync(CancellationToken ct) => SalvarAsync(true, ct);

    private async Task<IActionResult> SalvarAsync(bool enviar, CancellationToken ct)
    {
        if (!await CarregarAsync(ct)) return NotFound();
        var usuario = Usuario.Nome(User);

        Resultado res;
        if (Novo) (res, _) = await _servico.CriarAsync(Dados, enviar, usuario, ct);
        else res = await _servico.SalvarRevisaoAsync(Id!.Value, Dados, enviar, VeioDeAcoes ? OrigemRevisao.AcoesNecessarias : OrigemRevisao.Cadastro, usuario, ct);

        if (!res.Sucesso)
        {
            Erros.AddRange(res.Erros);
            return Page();
        }
        TempData["Mensagem"] = enviar
            ? "Enviado para aprovação do RH Admin. A ficha publicada muda quando for aprovada."
            : "Rascunho salvo. A ficha publicada não mudou.";
        return VeioDeAcoes
            ? RedirectToPage("/AcoesNecessarias", new { Tag, Pagina })
            : RedirectToPage("Index");
    }

    private async Task<bool> CarregarAsync(CancellationToken ct)
    {
        if (Id is int id)
        {
            Cargo = await _cargos.ObterAsync(id, ct);
            if (Cargo is null) return false;
            RevisaoEmAndamento = await _revisoes.ObterEmAndamentoAsync(id, ct);
            Tags = (await _acoes.AvaliarAsync(id, ct))?.Tags ?? Array.Empty<TagAcao>();
        }
        ViewData["DataAtualizacao"] = Visual.Data(Cargo?.DataUltimaAtualizacao);
        return true;
    }
}
