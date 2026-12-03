using Microsoft.EntityFrameworkCore;
using TrilhasCarreira.Dominio.Entidades;
using TrilhasCarreira.Dominio.Repositorios;

namespace TrilhasCarreira.Infraestrutura.Postgres.Repositorios;

public class CargoRepository : ICargoRepository
{
    private readonly TrilhasDbContext _db;
    public CargoRepository(TrilhasDbContext db) => _db = db;

    public Task<List<Cargo>> ListarAtivosAsync(CancellationToken ct = default) =>
        _db.Cargos.Where(c => c.Ativo).OrderBy(c => c.Titulo).ToListAsync(ct);

    public Task<Cargo?> ObterAsync(int id, CancellationToken ct = default) =>
        _db.Cargos.FirstOrDefaultAsync(c => c.Id == id && c.Ativo, ct);

    public async Task<(List<Cargo> Itens, int Total)> PesquisarAsync(string? busca, int pagina, int tamanho, CancellationToken ct = default)
    {
        var consulta = _db.Cargos.Where(c => c.Ativo);
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var padrao = $"%{busca.Trim()}%";
            consulta = consulta.Where(c => EF.Functions.ILike(c.Titulo, padrao)
                                        || (c.Area != null && EF.Functions.ILike(c.Area, padrao)));
        }
        var total = await consulta.CountAsync(ct);
        var itens = await consulta.OrderBy(c => c.Titulo)
            .Skip((pagina - 1) * tamanho).Take(tamanho)
            .ToListAsync(ct);
        return (itens, total);
    }

    public void Adicionar(Cargo cargo) => _db.Cargos.Add(cargo);
}

public class TrilhaRepository : ITrilhaRepository
{
    private readonly TrilhasDbContext _db;
    public TrilhaRepository(TrilhasDbContext db) => _db = db;

    public Task<List<Trilha>> ListarAtivasAsync(CancellationToken ct = default) =>
        _db.Trilhas.Where(t => t.Ativo)
            .Include(t => t.Etapas).ThenInclude(e => e.Cargo)
            .OrderBy(t => t.Nome)
            .AsSplitQuery()
            .ToListAsync(ct);

    public Task<Trilha?> ObterAsync(int id, CancellationToken ct = default) =>
        _db.Trilhas.Include(t => t.Etapas).ThenInclude(e => e.Cargo)
            .FirstOrDefaultAsync(t => t.Id == id && t.Ativo, ct);

    public void Adicionar(Trilha trilha) => _db.Trilhas.Add(trilha);

    public void SubstituirEtapas(Trilha trilha, IReadOnlyList<int> cargosEmOrdem)
    {
        _db.TrilhaEtapas.RemoveRange(trilha.Etapas);
        trilha.Etapas = cargosEmOrdem
            .Select((cargoId, i) => new TrilhaEtapa { CargoId = cargoId, Ordem = i + 1, Trilha = trilha })
            .ToList();
    }
}

public class RevisaoRepository : IRevisaoRepository
{
    private readonly TrilhasDbContext _db;
    public RevisaoRepository(TrilhasDbContext db) => _db = db;

    public Task<RevisaoCargo?> ObterAsync(int id, CancellationToken ct = default) =>
        _db.RevisoesCargo.Include(r => r.Cargo).FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<RevisaoCargo?> ObterEmAndamentoAsync(int cargoId, CancellationToken ct = default) =>
        _db.RevisoesCargo.FirstOrDefaultAsync(r => r.CargoId == cargoId
            && (r.Status == StatusRevisao.Rascunho || r.Status == StatusRevisao.AguardandoAprovacao), ct);

    public Task<List<RevisaoCargo>> ListarEmAndamentoAsync(CancellationToken ct = default) =>
        _db.RevisoesCargo.Include(r => r.Cargo)
            .Where(r => r.Status == StatusRevisao.Rascunho || r.Status == StatusRevisao.AguardandoAprovacao)
            .OrderBy(r => r.AtualizadaEm)
            .ToListAsync(ct);

    public void Adicionar(RevisaoCargo revisao) => _db.RevisoesCargo.Add(revisao);
}

public class IndicadoresQuery : IIndicadoresQuery
{
    private readonly TrilhasDbContext _db;
    public IndicadoresQuery(TrilhasDbContext db) => _db = db;

    public Task<int> ColaboradoresEmTrilhasAsync(CancellationToken ct = default) =>
        (from i in _db.InscricoesTrilha
         join t in _db.Trilhas on i.TrilhaId equals t.Id
         join c in _db.Colaboradores on i.ColaboradorId equals c.Id
         where t.Ativo && c.Ativo
         select i.ColaboradorId).Distinct().CountAsync(ct);

    public Task<int> ColaboradoresComCargoAsync(CancellationToken ct = default) =>
        _db.Colaboradores.CountAsync(c => c.Ativo && c.CargoAtualId != null, ct);

    public Task<List<ContagemPorItem>> ColaboradoresPorTrilhaAsync(CancellationToken ct = default) =>
        _db.Trilhas.Where(t => t.Ativo)
            .Select(t => new ContagemPorItem(t.Id, t.Nome,
                _db.InscricoesTrilha.Count(i => i.TrilhaId == t.Id
                    && _db.Colaboradores.Any(c => c.Id == i.ColaboradorId && c.Ativo))))
            .OrderByDescending(x => x.Quantidade).ThenBy(x => x.Nome)
            .ToListAsync(ct);

    public Task<List<ContagemPorItem>> ColaboradoresPorCargoAsync(int limite, CancellationToken ct = default) =>
        _db.Cargos.Where(c => c.Ativo)
            .Select(c => new ContagemPorItem(c.Id, c.Titulo,
                _db.Colaboradores.Count(k => k.Ativo && k.CargoAtualId == c.Id)))
            .OrderByDescending(x => x.Quantidade).ThenBy(x => x.Nome)
            .Take(limite)
            .ToListAsync(ct);

    public Task<List<ContagemPorItem>> CargosMaisVistosAsync(DateTime desde, int limite, CancellationToken ct = default) =>
        (from v in _db.VisualizacoesCargo
         join c in _db.Cargos on v.CargoId equals c.Id
         where v.Data >= desde && c.Ativo
         group v by new { c.Id, c.Titulo } into g
         orderby g.Count() descending, g.Key.Titulo
         select new ContagemPorItem(g.Key.Id, g.Key.Titulo, g.Count()))
        .Take(limite).ToListAsync(ct);

    public Task<List<ContagemPorItem>> CargosMaisFavoritadosAsync(int limite, CancellationToken ct = default) =>
        (from f in _db.Favoritos
         join c in _db.Cargos on f.CargoId equals c.Id
         where c.Ativo
         group f by new { c.Id, c.Titulo } into g
         orderby g.Count() descending, g.Key.Titulo
         select new ContagemPorItem(g.Key.Id, g.Key.Titulo, g.Count()))
        .Take(limite).ToListAsync(ct);
}
