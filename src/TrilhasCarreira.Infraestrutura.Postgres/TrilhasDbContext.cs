using Microsoft.EntityFrameworkCore;
using TrilhasCarreira.Dominio.Entidades;

namespace TrilhasCarreira.Infraestrutura.Postgres;

/// <summary>
/// Mapeamento (somente leitura) do banco PostgreSQL usado pelos indicadores. A estrutura das tabelas está em database/001_estrutura.sql;
/// os nomes em snake_case vêm de UseSnakeCaseNamingConvention (ver DependencyInjection).
/// </summary>
public class TrilhasDbContext : DbContext
{
    public TrilhasDbContext(DbContextOptions<TrilhasDbContext> options) : base(options) { }

    public DbSet<Cargo> Cargos => Set<Cargo>();
    public DbSet<Trilha> Trilhas => Set<Trilha>();
    public DbSet<TrilhaEtapa> TrilhaEtapas => Set<TrilhaEtapa>();
    public DbSet<Colaborador> Colaboradores => Set<Colaborador>();
    public DbSet<InscricaoTrilha> InscricoesTrilha => Set<InscricaoTrilha>();
    public DbSet<Favorito> Favoritos => Set<Favorito>();
    public DbSet<VisualizacaoCargo> VisualizacoesCargo => Set<VisualizacaoCargo>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Cargo>(e =>
        {
            e.ToTable("cargos");
            e.Property(x => x.Titulo).HasMaxLength(150).IsRequired();
            e.Property(x => x.Area).HasMaxLength(120);
            e.Property(x => x.Setor).HasMaxLength(120);
            e.Property(x => x.Familia).HasMaxLength(120);
            e.Property(x => x.Cbo).HasMaxLength(20);
            e.Property(x => x.SalarioBase).HasPrecision(12, 2);
            e.OwnsMany(x => x.Competencias, c =>
            {
                c.ToTable("cargo_competencias");
                c.WithOwner().HasForeignKey("CargoId");
                c.HasKey(x => x.Id);
                c.Property(x => x.Nome).HasMaxLength(150).IsRequired();
            });
        });

        b.Entity<Trilha>(e =>
        {
            e.ToTable("trilhas");
            e.Property(x => x.Nome).HasMaxLength(150).IsRequired();
            e.Property(x => x.Area).HasMaxLength(120);
            e.Ignore(x => x.EtapasOrdenadas);
            e.HasMany(x => x.Etapas).WithOne(x => x.Trilha!).HasForeignKey(x => x.TrilhaId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<TrilhaEtapa>(e =>
        {
            e.ToTable("trilha_etapas");
            e.HasOne(x => x.Cargo).WithMany().HasForeignKey(x => x.CargoId);
            // Declarados para o EF ordenar exclusões antes das inclusões ao reordenar etapas.
            e.HasIndex(x => new { x.TrilhaId, x.Ordem }).IsUnique();
            e.HasIndex(x => new { x.TrilhaId, x.CargoId }).IsUnique();
        });

        b.Entity<Colaborador>(e =>
        {
            e.ToTable("colaboradores");
            e.Property(x => x.Nome).HasMaxLength(150).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.HasOne(x => x.CargoAtual).WithMany().HasForeignKey(x => x.CargoAtualId);
        });

        b.Entity<InscricaoTrilha>(e =>
        {
            e.ToTable("inscricoes_trilha");
            e.HasOne<Colaborador>().WithMany().HasForeignKey(x => x.ColaboradorId);
            e.HasOne<Trilha>().WithMany().HasForeignKey(x => x.TrilhaId);
        });

        b.Entity<Favorito>(e =>
        {
            e.ToTable("favoritos");
            e.HasOne<Colaborador>().WithMany().HasForeignKey(x => x.ColaboradorId);
            e.HasOne<Cargo>().WithMany().HasForeignKey(x => x.CargoId);
        });

        b.Entity<VisualizacaoCargo>(e =>
        {
            e.ToTable("visualizacoes_cargo");
            e.HasOne<Cargo>().WithMany().HasForeignKey(x => x.CargoId);
        });
    }
}
