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

    // Ordena num tipo anônimo e só depois cria o ContagemPorItem: o EF não traduz
    // OrderBy sobre propriedades de um record criado por construtor.
    public async Task<List<ContagemPorItem>> ColaboradoresPorTrilhaAsync(CancellationToken ct = default) =>
        (await _db.Trilhas.Where(t => t.Ativo)
            .Select(t => new
            {
                t.Id,
                t.Nome,
                Quantidade = _db.InscricoesTrilha.Count(i => i.TrilhaId == t.Id
                    && _db.Colaboradores.Any(c => c.Id == i.ColaboradorId && c.Ativo))
            })
            .OrderByDescending(x => x.Quantidade).ThenBy(x => x.Nome)
            .ToListAsync(ct))
        .Select(x => new ContagemPorItem(x.Id, x.Nome, x.Quantidade))
        .ToList();

    public async Task<List<ContagemPorItem>> ColaboradoresPorCargoAsync(int limite, CancellationToken ct = default) =>
        (await _db.Cargos.Where(c => c.Ativo)
            .Select(c => new
            {
                c.Id,
                Nome = c.Titulo,
                Quantidade = _db.Colaboradores.Count(k => k.Ativo && k.CargoAtualId == c.Id)
            })
            .OrderByDescending(x => x.Quantidade).ThenBy(x => x.Nome)
            .Take(limite)
            .ToListAsync(ct))
        .Select(x => new ContagemPorItem(x.Id, x.Nome, x.Quantidade))
        .ToList();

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
