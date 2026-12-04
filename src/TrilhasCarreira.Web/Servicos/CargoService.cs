using TrilhasCarreira.Dominio.Entidades;
using TrilhasCarreira.Dominio.Repositorios;

namespace TrilhasCarreira.Web.Servicos;

/// <summary>
/// Cadastro de cargos e fluxo de revisão: toda criação ou alteração vira uma revisão,
/// que só muda a ficha publicada quando o RH Admin aprova (RN04).
/// </summary>
public class CargoService
{
    private readonly ICargoRepository _cargos;
    private readonly ITrilhaRepository _trilhas;
    private readonly IRevisaoRepository _revisoes;
    private readonly IUnidadeDeTrabalho _uow;
    private readonly TimeProvider _relogio;

    public CargoService(ICargoRepository cargos, ITrilhaRepository trilhas, IRevisaoRepository revisoes,
        IUnidadeDeTrabalho uow, TimeProvider relogio)
    {
        _cargos = cargos;
        _trilhas = trilhas;
        _revisoes = revisoes;
        _uow = uow;
        _relogio = relogio;
    }

    public static List<string> Validar(DadosCargo d)
    {
        var erros = new List<string>();
        if (string.IsNullOrWhiteSpace(d.Titulo)) erros.Add("Informe o título do cargo.");
        else if (d.Titulo.Trim().Length > 150) erros.Add("O título pode ter até 150 caracteres.");
        if (d.Cbo?.Trim().Length > 20) erros.Add("O CBO pode ter até 20 caracteres.");
        if (d.SalarioBase is < 0) erros.Add("O salário-base não pode ser negativo.");
        if (d.Competencias.Any(c => c.Length > 150)) erros.Add("Cada competência pode ter até 150 caracteres.");
        return erros;
    }

    /// <summary>Cria um cargo novo, ainda não publicado, com a revisão que o RH Admin vai aprovar.</summary>
    public async Task<(Resultado Resultado, int? CargoId)> CriarAsync(DadosCargo dados, bool enviarParaAprovacao, string usuario, CancellationToken ct = default)
    {
        var erros = Validar(dados);
        if (erros.Count > 0) return (Resultado.Falha(erros), null);

        var agora = DateTime.UtcNow;
        var cargo = new Cargo { Publicado = false, Ativo = true, CriadoEm = agora, AtualizadoEm = agora };
        cargo.AplicarDados(dados);
        _cargos.Adicionar(cargo);

        var revisao = NovaRevisao(cargo.Id, dados, enviarParaAprovacao, OrigemRevisao.NovoCargo, usuario);
        revisao.Cargo = cargo; // o banco liga a revisão ao cargo novo na mesma gravação
        _revisoes.Adicionar(revisao);
        await _uow.SalvarAsync(ct);
        return (Resultado.Ok(), cargo.Id);
    }

    /// <summary>Grava (ou atualiza) a revisão em andamento de um cargo existente.</summary>
    public async Task<Resultado> SalvarRevisaoAsync(int cargoId, DadosCargo dados, bool enviarParaAprovacao,
        OrigemRevisao origem, string usuario, CancellationToken ct = default)
    {
        var erros = Validar(dados);
        if (erros.Count > 0) return Resultado.Falha(erros);
        if (await _cargos.ObterAsync(cargoId, ct) is null) return Resultado.Falha("Cargo não encontrado.");

        var revisao = await _revisoes.ObterEmAndamentoAsync(cargoId, ct);
        if (revisao is null)
        {
            _revisoes.Adicionar(NovaRevisao(cargoId, dados, enviarParaAprovacao, origem, usuario));
        }
        else
        {
            revisao.Dados = dados;
            revisao.Status = enviarParaAprovacao ? StatusRevisao.AguardandoAprovacao : StatusRevisao.Rascunho;
            revisao.AtualizadaEm = DateTime.UtcNow;
        }
        await _uow.SalvarAsync(ct);
        return Resultado.Ok();
    }

    /// <summary>RH Admin aprova: a ficha recebe os dados, é publicada e a data de atualização vira hoje.</summary>
    public async Task<Resultado> AprovarAsync(int revisaoId, string usuario, CancellationToken ct = default)
    {
        var revisao = await _revisoes.ObterAsync(revisaoId, ct);
        if (revisao is null || !revisao.EmAndamento) return Resultado.Falha("Revisão não encontrada ou já decidida.");
        var cargo = await _cargos.ObterAsync(revisao.CargoId, ct);
        if (cargo is null) return Resultado.Falha("O cargo desta revisão foi excluído.");

        var erros = Validar(revisao.Dados);
        if (erros.Count > 0) return Resultado.Falha(erros);

        cargo.AplicarDados(revisao.Dados);
        cargo.Publicado = true;
        cargo.DataUltimaAtualizacao = _relogio.Hoje();
        cargo.AtualizadoEm = DateTime.UtcNow;

        revisao.Status = StatusRevisao.Aprovada;
        revisao.DecididaPor = usuario;
        revisao.DecididaEm = revisao.AtualizadaEm = DateTime.UtcNow;
        await _uow.SalvarAsync(ct);
        return Resultado.Ok();
    }

    public async Task<Resultado> ReprovarAsync(int revisaoId, string? motivo, string usuario, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(motivo)) return Resultado.Falha("Informe o motivo da reprovação.");
        var revisao = await _revisoes.ObterAsync(revisaoId, ct);
        if (revisao is null || !revisao.EmAndamento) return Resultado.Falha("Revisão não encontrada ou já decidida.");

        revisao.Status = StatusRevisao.Reprovada;
        revisao.Motivo = motivo.Trim();
        revisao.DecididaPor = usuario;
        revisao.DecididaEm = revisao.AtualizadaEm = DateTime.UtcNow;

        // Cargo novo reprovado não chega a existir para o colaborador.
        if (revisao.Origem == OrigemRevisao.NovoCargo && await _cargos.ObterAsync(revisao.CargoId, ct) is { Publicado: false } novo)
            novo.Ativo = false;

        await _uow.SalvarAsync(ct);
        return Resultado.Ok();
    }

    /// <summary>Exclusão lógica. Bloqueada se o cargo ainda faz parte de alguma trilha.</summary>
    public async Task<Resultado> ExcluirAsync(int cargoId, string usuario, CancellationToken ct = default)
    {
        var cargo = await _cargos.ObterAsync(cargoId, ct);
        if (cargo is null) return Resultado.Falha("Cargo não encontrado.");

        var trilhas = (await _trilhas.ListarAtivasAsync(ct))
            .Where(t => t.Etapas.Any(e => e.CargoId == cargoId)).Select(t => t.Nome).ToList();
        if (trilhas.Count > 0)
            return Resultado.Falha($"Retire o cargo da(s) trilha(s) {string.Join(", ", trilhas)} antes de excluir.");

        cargo.Ativo = false;
        cargo.AtualizadoEm = DateTime.UtcNow;
        if (await _revisoes.ObterEmAndamentoAsync(cargoId, ct) is { } revisao)
        {
            revisao.Status = StatusRevisao.Reprovada;
            revisao.Motivo = "Cargo excluído.";
            revisao.DecididaPor = usuario;
            revisao.DecididaEm = revisao.AtualizadaEm = DateTime.UtcNow;
        }
        await _uow.SalvarAsync(ct);
        return Resultado.Ok();
    }

    private static RevisaoCargo NovaRevisao(int cargoId, DadosCargo dados, bool enviar, OrigemRevisao origem, string usuario)
    {
        var agora = DateTime.UtcNow;
        return new RevisaoCargo
        {
            CargoId = cargoId,
            Dados = dados,
            Status = enviar ? StatusRevisao.AguardandoAprovacao : StatusRevisao.Rascunho,
            Origem = origem,
            CriadaPor = usuario,
            CriadaEm = agora,
            AtualizadaEm = agora
        };
    }

    /// <summary>Campos que mudam entre a ficha publicada e a revisão (para a tela de aprovação).</summary>
    public static List<(string Campo, string? Atual, string? Proposto)> Diferencas(Cargo cargo, DadosCargo proposto)
    {
        var atual = cargo.ExtrairDados();
        var lista = new (string, string?, string?)[]
        {
            ("Título", atual.Titulo, proposto.Titulo),
            ("Cargo de liderança", atual.Lideranca ? "Sim" : "Não", proposto.Lideranca ? "Sim" : "Não"),
            ("Porta de entrada em todas as trilhas", atual.PortaDeEntrada ? "Sim" : "Não", proposto.PortaDeEntrada ? "Sim" : "Não"),
            ("Área", atual.Area, proposto.Area),
            ("Setor", atual.Setor, proposto.Setor),
            ("Família de cargos", atual.Familia, proposto.Familia),
            ("CBO", atual.Cbo, proposto.Cbo),
            ("Salário-base", atual.SalarioBase?.ToString("N2"), proposto.SalarioBase?.ToString("N2")),
            ("Missão do cargo", atual.MissaoDoCargo, proposto.MissaoDoCargo),
            ("Descrição sumária", atual.DescricaoSumaria, proposto.DescricaoSumaria),
            ("Atividades e responsabilidades", atual.AtividadesResponsabilidades, proposto.AtividadesResponsabilidades),
            ("Processos da área", atual.ProcessosDaArea, proposto.ProcessosDaArea),
            ("Competências", Linhas(atual.Competencias), Linhas(proposto.Competencias)),
            ("Requisitos técnicos", atual.RequisitosTecnicos, proposto.RequisitosTecnicos),
            ("Indicadores de resultado", atual.IndicadoresDeResultado, proposto.IndicadoresDeResultado),
            ("Critérios de sucesso", atual.CriteriosDeSucesso, proposto.CriteriosDeSucesso)
        };
        return lista.Where(x => Normalizar(x.Item2) != Normalizar(x.Item3)).ToList();
    }

    private static string? Linhas(List<string> itens) => itens.Count == 0 ? null : string.Join("\n", itens);

    private static string Normalizar(string? s) => (s ?? string.Empty).Trim();
}
