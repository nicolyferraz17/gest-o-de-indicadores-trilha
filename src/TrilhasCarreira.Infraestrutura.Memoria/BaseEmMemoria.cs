using System.Text.Json;
using TrilhasCarreira.Dominio.Entidades;

namespace TrilhasCarreira.Infraestrutura.Memoria;

/// <summary>
/// Banco em memória para demonstração e testes, sem PostgreSQL.
/// Carrega os 39 cargos da planilha do RH e as 6 trilhas propostas. Com <c>gerarDemonstracao</c>,
/// cria colaboradores, inscrições, favoritos e visualizações FICTÍCIOS para os indicadores terem o que mostrar.
/// Os dados se perdem quando a aplicação para.
/// </summary>
public class BaseEmMemoria
{
    private readonly object _trava = new();
    public object Trava => _trava;

    public List<Cargo> Cargos { get; } = new();
    public List<Trilha> Trilhas { get; } = new();
    public List<Colaborador> Colaboradores { get; } = new();
    public List<InscricaoTrilha> Inscricoes { get; } = new();
    public List<Favorito> Favoritos { get; } = new();
    public List<VisualizacaoCargo> Visualizacoes { get; } = new();
    public List<RevisaoCargo> Revisoes { get; } = new();

    private int _proximoCargo, _proximaTrilha, _proximaEtapa, _proximaRevisao;
    public int NovoIdCargo() => Interlocked.Increment(ref _proximoCargo);
    public int NovoIdTrilha() => Interlocked.Increment(ref _proximaTrilha);
    public int NovoIdEtapa() => Interlocked.Increment(ref _proximaEtapa);
    public int NovoIdRevisao() => Interlocked.Increment(ref _proximaRevisao);

    public BaseEmMemoria(bool gerarDemonstracao)
    {
        CarregarDadosIniciais();
        if (gerarDemonstracao) GerarDemonstracao();
    }

    private record ArquivoInicial(List<Cargo> Cargos, List<TrilhaInicial> Trilhas);
    private record TrilhaInicial(int Id, string Nome, string? Area, List<int> Cargos);

    private void CarregarDadosIniciais()
    {
        using var stream = typeof(BaseEmMemoria).Assembly.GetManifestResourceStream("dados-iniciais.json")
                           ?? throw new InvalidOperationException("dados-iniciais.json não encontrado.");
        var dados = JsonSerializer.Deserialize<ArquivoInicial>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var agora = DateTime.UtcNow;

        foreach (var c in dados.Cargos)
        {
            c.Publicado = true;
            c.Ativo = true;
            c.CriadoEm = c.AtualizadoEm = agora;
            Cargos.Add(c);
        }
        _proximoCargo = Cargos.Max(c => c.Id);

        foreach (var t in dados.Trilhas)
        {
            var trilha = new Trilha { Id = t.Id, Nome = t.Nome, Area = t.Area, CriadoEm = agora, AtualizadoEm = agora };
            trilha.Etapas = t.Cargos.Select((cargoId, i) => new TrilhaEtapa
            {
                Id = NovoIdEtapa(), TrilhaId = t.Id, CargoId = cargoId, Ordem = i + 1,
                Trilha = trilha, Cargo = Cargos.First(c => c.Id == cargoId)
            }).ToList();
            Trilhas.Add(trilha);
        }
        _proximaTrilha = Trilhas.Max(t => t.Id);
    }

    private void GerarDemonstracao()
    {
        var aleatorio = new Random(2026);
        var agora = DateTime.UtcNow;
        var cargosDeEntrada = Trilhas.SelectMany(t => t.EtapasOrdenadas.Take(3)).Select(e => e.CargoId).ToList();

        for (var i = 1; i <= 400; i++)
        {
            Colaboradores.Add(new Colaborador
            {
                Id = i,
                Nome = $"Colaborador demonstração {i:000}",
                Email = $"demo{i:000}@exemplo.local",
                CargoAtualId = cargosDeEntrada[aleatorio.Next(cargosDeEntrada.Count)]
            });
        }

        var id = 0;
        foreach (var col in Colaboradores.Where(_ => aleatorio.NextDouble() < 0.45))
        {
            var trilha = Trilhas.FirstOrDefault(t => t.Etapas.Any(e => e.CargoId == col.CargoAtualId)) ?? Trilhas[0];
            Inscricoes.Add(new InscricaoTrilha { Id = ++id, ColaboradorId = col.Id, TrilhaId = trilha.Id, CriadaEm = agora.AddDays(-aleatorio.Next(90)) });

            var acima = trilha.EtapasOrdenadas.SkipWhile(e => e.CargoId != col.CargoAtualId).Skip(1).Take(2).ToList();
            foreach (var destino in acima.Where(_ => aleatorio.NextDouble() < 0.6))
                Favoritos.Add(new Favorito { Id = Favoritos.Count + 1, ColaboradorId = col.Id, CargoId = destino.CargoId, CriadoEm = agora.AddDays(-aleatorio.Next(90)) });
        }

        long v = 0;
        foreach (var col in Colaboradores)
        {
            var trilha = Trilhas.FirstOrDefault(t => t.Etapas.Any(e => e.CargoId == col.CargoAtualId)) ?? Trilhas[0];
            foreach (var etapa in trilha.EtapasOrdenadas.Where(_ => aleatorio.NextDouble() < 0.35))
                Visualizacoes.Add(new VisualizacaoCargo { Id = ++v, ColaboradorId = col.Id, CargoId = etapa.CargoId, Data = agora.AddDays(-aleatorio.Next(120)) });
        }
    }
}
