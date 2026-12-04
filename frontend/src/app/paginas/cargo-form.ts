import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Observable, forkJoin, map, of, switchMap } from 'rxjs';
import { Api } from '../api/api.service';
import { Cargo, DadosCargo, DetalheRevisao } from '../api/modelos';
import { Cabecalho, Migalha } from '../compartilhado/cabecalho';
import { Erros } from '../compartilhado/erros';
import { errosDaApi, fmt } from '../compartilhado/formatos';
import { Mensagens } from '../compartilhado/mensagens';

interface Carregado {
  cargo: Cargo | null;
  revisao: DetalheRevisao | null;
}

type Formulario = Omit<DadosCargo, 'competencias'> & { competenciasTexto: string };

const VAZIO: Formulario = {
  titulo: '',
  lideranca: false,
  portaDeEntrada: false,
  area: null,
  setor: null,
  familia: null,
  cbo: null,
  missaoDoCargo: null,
  descricaoSumaria: null,
  atividadesResponsabilidades: null,
  processosDaArea: null,
  requisitosTecnicos: null,
  indicadoresDeResultado: null,
  criteriosDeSucesso: null,
  salarioBase: null,
  competenciasTexto: '',
};

/**
 * Novo cargo: POST /api/cargos?enviar=
 * Cargo existente: GET /api/cargos/{id}, a revisão em andamento (GET /api/revisoes e /api/revisoes/{id}),
 * PUT /api/cargos/{id}/revisao?enviar= e DELETE /api/cargos/{id}
 */
@Component({
  selector: 'app-cargo-form',
  imports: [FormsModule, RouterLink, Cabecalho, Erros],
  template: `
    <app-cabecalho [titulo]="titulo()" [caminho]="caminho()">
      @if (novo()) {
        O cargo novo só aparece para o colaborador depois que o RH Admin aprovar.
      } @else {
        As alterações ficam numa revisão. A ficha publicada só muda quando o RH Admin aprovar.
      }
    </app-cabecalho>

    @if (carregado.error(); as e) {
      <app-erros [erros]="erros(e)" />
    }
    <app-erros [erros]="errosForm()" />

    @if (carregado.hasValue()) {
      @let c = carregado.value();
      @if (c.cargo; as cargo) {
        <div class="meta-revisao cartao cartao-compacto">
          <span>Situação: <b>{{ cargo.publicado ? 'Publicado' : 'Aguardando 1ª aprovação' }}</b></span>
          <span>Última atualização aprovada: <b>{{ fmt.data(cargo.dataUltimaAtualizacao) }}</b></span>
          <span>Salário-base publicado: <b>{{ fmt.moeda(cargo.salarioBase) }}</b></span>
        </div>
      }
      @if (c.revisao; as r) {
        <div class="alerta alerta-info" role="status">
          Este cargo tem uma revisão em andamento ({{ fmt.status(r.status) }}, de {{ r.criadaPor }}, atualizada em
          {{ fmt.dataHora(r.atualizadaEm) }}). O formulário mostra a versão proposta; salvar atualiza essa mesma revisão.
          <a [routerLink]="['/revisoes', r.id]">Ver diferenças e aprovar</a>
        </div>
      }
    }

    @if (form(); as f) {
      <form class="cartao formulario" (submit)="$event.preventDefault(); salvar(true)">
        <fieldset>
          <legend>Identificação</legend>
          <div class="grade-campos">
            <label>Título do cargo
              <input name="titulo" [(ngModel)]="f.titulo" maxlength="150" required />
            </label>
            <label>CBO
              <input name="cbo" [(ngModel)]="f.cbo" maxlength="20" />
            </label>
            <label>Área
              <input name="area" [(ngModel)]="f.area" />
            </label>
            <label>Setor
              <input name="setor" [(ngModel)]="f.setor" />
            </label>
            <label>Família de cargos
              <input name="familia" [(ngModel)]="f.familia" />
            </label>
            <label>Salário-base (R$) <span class="dica">Visível só para o RH. Nunca aparece para o colaborador.</span>
              <input name="salarioBase" type="number" min="0" step="0.01" [(ngModel)]="f.salarioBase" />
            </label>
          </div>
          <label class="checkbox"><input type="checkbox" name="lideranca" [(ngModel)]="f.lideranca" /> Cargo de liderança</label>
          <label class="checkbox"><input type="checkbox" name="portaDeEntrada" [(ngModel)]="f.portaDeEntrada" />
            Porta de entrada em todas as trilhas <span class="dica">Ex.: Jovem Aprendiz, Estagiário. Aparece antes da etapa 1 em toda trilha, sem precisar adicionar.</span>
          </label>
        </fieldset>

        <fieldset>
          <legend>Ficha do cargo</legend>
          <label>Missão do cargo<textarea name="missao" rows="3" [(ngModel)]="f.missaoDoCargo"></textarea></label>
          <label>Descrição sumária<textarea name="descricao" rows="3" [(ngModel)]="f.descricaoSumaria"></textarea></label>
          <label>Atividades e responsabilidades<textarea name="atividades" rows="5" [(ngModel)]="f.atividadesResponsabilidades"></textarea></label>
          <label>Processos da área<textarea name="processos" rows="3" [(ngModel)]="f.processosDaArea"></textarea></label>
          <label>Competências <span class="dica">Uma por linha. Marcadores e linhas repetidas são ignorados.</span>
            <textarea name="competencias" rows="6" [(ngModel)]="f.competenciasTexto"></textarea>
          </label>
          <label>Requisitos técnicos<textarea name="requisitos" rows="4" [(ngModel)]="f.requisitosTecnicos"></textarea></label>
          <label>Indicadores de resultado<textarea name="indicadores" rows="3" [(ngModel)]="f.indicadoresDeResultado"></textarea></label>
          <label>Critérios de sucesso<textarea name="criterios" rows="3" [(ngModel)]="f.criteriosDeSucesso"></textarea></label>
        </fieldset>

        <div class="rodape-form">
          <div class="acoes-linha">
            <a class="link-acao" [routerLink]="voltarPara().link" [queryParams]="voltarPara().query">Voltar</a>
            @if (!novo()) {
              @if (confirmandoExclusao()) {
                <button type="button" class="link-botao perigo" [disabled]="salvando()" (click)="excluir()">Confirmar exclusão do cargo</button>
                <button type="button" class="link-botao" (click)="confirmandoExclusao.set(false)">Cancelar</button>
              } @else {
                <button type="button" class="link-botao perigo" (click)="confirmandoExclusao.set(true)">Excluir cargo</button>
              }
            }
          </div>
          <div class="botoes">
            <button type="button" class="botao botao-secundario" [disabled]="salvando()" (click)="salvar(false)">Salvar rascunho</button>
            <button type="submit" class="botao botao-primario" [disabled]="salvando()">Enviar para aprovação</button>
          </div>
        </div>
      </form>
    } @else if (carregado.isLoading()) {
      <p class="carregando">Carregando ficha…</p>
    }
  `,
})
export class CargoFormPagina {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly mensagens = inject(Mensagens);
  protected readonly fmt = fmt;
  protected readonly erros = errosDaApi;

  /** Parâmetro de rota (ausente em /cargos/novo) e query params de quem veio de "Ações necessárias". */
  readonly id = input<string | undefined>();
  readonly origem = input<string | undefined>();
  readonly tag = input<string | undefined>();
  readonly pagina = input<string | undefined>();

  protected readonly cargoId = computed(() => (this.id() ? Number(this.id()) : null));
  protected readonly novo = computed(() => this.cargoId() === null);

  protected readonly carregado = rxResource<Carregado, number | null>({
    params: () => this.cargoId(),
    stream: ({ params: id }) => {
      if (id === null) return of({ cargo: null, revisao: null });
      return forkJoin([this.api.cargo(id), this.api.revisoes()]).pipe(
        switchMap(([cargo, revisoes]) => {
          const emAndamento = revisoes.find((r) => r.cargoId === id);
          return emAndamento
            ? this.api.revisao(emAndamento.id).pipe(map((revisao) => ({ cargo, revisao })))
            : of({ cargo, revisao: null });
        }),
      );
    },
  });

  /** Valores do formulário: a revisão em andamento, senão a ficha publicada, senão vazio. */
  protected readonly form = linkedSignal<Formulario | null>(() => {
    if (!this.carregado.hasValue()) return null;
    const { cargo, revisao } = this.carregado.value();
    if (revisao) return paraFormulario(revisao.dados);
    if (cargo) return paraFormulario({ ...cargo, competencias: [...cargo.competencias].sort((a, b) => a.ordem - b.ordem).map((x) => x.nome) });
    return { ...VAZIO };
  });

  protected readonly titulo = computed(() => {
    if (this.novo()) return 'Cadastrar cargo';
    const c = this.carregado.hasValue() ? this.carregado.value().cargo : null;
    return c ? `Editar cargo: ${c.titulo}` : 'Editar cargo';
  });

  protected readonly voltarPara = computed(() =>
    this.origem() === 'acoes'
      ? { link: '/acoes-necessarias', query: { tag: this.tag() ?? null, pagina: this.pagina() ?? null } }
      : { link: '/cargos', query: {} },
  );

  protected readonly caminho = computed<Migalha[]>(() =>
    this.origem() === 'acoes'
      ? [{ rotulo: 'Indicadores', link: '/indicadores' }, { rotulo: 'Ações necessárias', link: '/acoes-necessarias' }, { rotulo: 'Revisar cargo' }]
      : [{ rotulo: 'Cadastre um cargo', link: '/cargos' }, { rotulo: this.novo() ? 'Novo cargo' : 'Editar' }],
  );

  protected readonly salvando = signal(false);
  protected readonly errosForm = signal<string[]>([]);
  protected readonly confirmandoExclusao = signal(false);

  protected salvar(enviar: boolean): void {
    const f = this.form();
    if (!f) return;
    if (!f.titulo.trim()) {
      this.errosForm.set(['Informe o título do cargo.']);
      return;
    }
    const dados = paraDados(f);
    const id = this.cargoId();
    this.salvando.set(true);
    this.errosForm.set([]);

    const pedido: Observable<unknown> =
      id === null ? this.api.criarCargo(dados, enviar) : this.api.salvarRevisaoCargo(id, dados, enviar);
    pedido.subscribe({
      next: () => {
        const texto =
          id === null
            ? enviar
              ? 'Cargo criado e enviado para aprovação.'
              : 'Cargo criado como rascunho. Envie para aprovação quando estiver pronto.'
            : enviar
              ? 'Alterações enviadas para aprovação. A ficha publicada muda quando o RH Admin aprovar.'
              : 'Rascunho salvo. A ficha publicada não mudou.';
        this.mensagens.aposNavegar({ tipo: 'sucesso', texto });
        const volta = this.voltarPara();
        this.router.navigate([volta.link], { queryParams: volta.query });
      },
      error: (e) => {
        this.salvando.set(false);
        this.errosForm.set(errosDaApi(e));
      },
    });
  }

  protected excluir(): void {
    const id = this.cargoId();
    if (id === null) return;
    this.salvando.set(true);
    this.api.excluirCargo(id).subscribe({
      next: () => {
        this.mensagens.aposNavegar({ tipo: 'sucesso', texto: 'Cargo excluído.' });
        this.router.navigate(['/cargos']);
      },
      error: (e) => {
        this.salvando.set(false);
        this.confirmandoExclusao.set(false);
        this.errosForm.set(errosDaApi(e));
      },
    });
  }
}

/** Copia só os campos editáveis (a ficha publicada traz também id, datas etc.). */
function paraFormulario(d: DadosCargo): Formulario {
  const f: Record<string, unknown> = { ...VAZIO };
  for (const campo of Object.keys(VAZIO)) {
    const valor = (d as unknown as Record<string, unknown>)[campo];
    if (valor !== undefined) f[campo] = valor;
  }
  f['competenciasTexto'] = (d.competencias ?? []).join('\n');
  return f as Formulario;
}

function paraDados(f: Formulario): DadosCargo {
  const { competenciasTexto, ...resto } = f;
  const salario = resto.salarioBase as number | string | null;
  return {
    ...resto,
    salarioBase: salario === null || salario === '' ? null : Number(salario),
    competencias: competenciasTexto.split('\n').map((c) => c.trim()).filter((c) => c.length > 0),
  };
}
