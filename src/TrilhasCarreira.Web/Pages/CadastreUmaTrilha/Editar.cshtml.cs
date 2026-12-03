using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using TrilhasCarreira.Dominio.Repositorios;
using TrilhasCarreira.Web.Servicos;

namespace TrilhasCarreira.Web.Pages.CadastreUmaTrilha;

public class EditarModel : PageModel
{
    private readonly ITrilhaRepository _trilhas;
    private readonly ICargoRepository _cargos;
    private readonly TrilhaService _servico;

    public EditarModel(ITrilhaRepository trilhas, ICargoRepository cargos, TrilhaService servico)
    {
        _trilhas = trilhas;
        _cargos = cargos;
        _servico = servico;
    }

    public class EtapaFormulario
    {
        public int CargoId { get; set; }
        public int Ordem { get; set; }
        public bool Remover { get; set; }
    }

    /// <summary>Vazio = trilha nova.</summary>
    [BindProperty(SupportsGet = true)] public int? Id { get; set; }
    [BindProperty] public string Nome { get; set; } = string.Empty;
    [BindProperty] public string? Area { get; set; }
    [BindProperty] public string? Descricao { get; set; }
    [BindProperty] public List<EtapaFormulario> Etapas { get; set; } = new();
    [BindProperty] public int? NovoCargoId { get; set; }

    public List<SelectListItem> OpcoesCargo { get; private set; } = new();
    public Dictionary<int, string> NomesCargo { get; private set; } = new();
    public List<string> Erros { get; } = new();
    public bool Novo => Id is null;

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (Id is int id)
        {
            var trilha = await _trilhas.ObterAsync(id, ct);
            if (trilha is null) return NotFound();
            Nome = trilha.Nome;
            Area = trilha.Area;
            Descricao = trilha.Descricao;
            Etapas = trilha.EtapasOrdenadas.Select(e => new EtapaFormulario { CargoId = e.CargoId, Ordem = e.Ordem }).ToList();
        }
        await CarregarCargosAsync(ct);
        return Page();
    }

    /// <summary>Acrescenta o cargo escolhido ao fim da trilha (sem salvar).</summary>
    public async Task<IActionResult> OnPostAdicionarAsync(CancellationToken ct)
    {
        var etapas = Organizar();
        if (NovoCargoId is int novo)
        {
            if (etapas.Any(e => e.CargoId == novo)) Erros.Add("Esse cargo já está na trilha.");
            else etapas.Add(new EtapaFormulario { CargoId = novo, Ordem = etapas.Count + 1 });
        }
        Etapas = etapas;
        NovoCargoId = null;
        ModelState.Clear();
        await CarregarCargosAsync(ct);
        return Page();
    }

    /// <summary>Aplica a nova ordem e as remoções marcadas (sem salvar).</summary>
    public async Task<IActionResult> OnPostReordenarAsync(CancellationToken ct)
    {
        Etapas = Organizar();
        ModelState.Clear();
        await CarregarCargosAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostSalvarAsync(CancellationToken ct)
    {
        if (Id is int id && await _trilhas.ObterAsync(id, ct) is null) return NotFound();
        var etapas = Organizar();
        var (res, _) = await _servico.SalvarAsync(Id, Nome, Area, Descricao, etapas.Select(e => e.CargoId).ToList(), ct);
        if (!res.Sucesso)
        {
            Erros.AddRange(res.Erros);
            Etapas = etapas;
            ModelState.Clear();
            await CarregarCargosAsync(ct);
            return Page();
        }
        TempData["Mensagem"] = "Trilha salva.";
        TempData["Avisos"] = string.Join('\n', res.Avisos);
        return RedirectToPage("Index");
    }

    /// <summary>Tira as etapas marcadas para remover e renumera pela ordem digitada.</summary>
    private List<EtapaFormulario> Organizar() =>
        Etapas.Where(e => !e.Remover)
            .Select((e, i) => (e, i))
            .OrderBy(x => x.e.Ordem).ThenBy(x => x.i)
            .Select((x, i) => new EtapaFormulario { CargoId = x.e.CargoId, Ordem = i + 1 })
            .ToList();

    private async Task CarregarCargosAsync(CancellationToken ct)
    {
        var cargos = await _cargos.ListarAtivosAsync(ct);
        NomesCargo = cargos.ToDictionary(c => c.Id, c => c.Titulo);
        var naTrilha = Etapas.Select(e => e.CargoId).ToHashSet();
        OpcoesCargo = cargos.Where(c => !naTrilha.Contains(c.Id))
            .Select(c => new SelectListItem($"{c.Titulo}{(c.Area is null ? "" : " — " + c.Area)}", c.Id.ToString()))
            .ToList();
    }
}
