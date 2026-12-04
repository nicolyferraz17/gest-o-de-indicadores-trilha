import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { of } from 'rxjs';
import { Api } from '../api/api.service';
import { Cargo, DetalheTrilha } from '../api/modelos';
import { Cabecalho } from '../compartilhado/cabecalho';
import { Erros } from '../compartilhado/erros';
import { errosDaApi, fmt } from '../compartilhado/formatos';
import { Mensagens } from '../compartilhado/mensagens';

interface Etapa {
  cargoId: number;
  titulo: string;
  salarioBase: number | null;
}

interface DadosTrilha {
  nome: string;
  area: string;
  descricao: string;
}

/** Sem acento e em minúsculas, para comparar e buscar ("Operacoes" = "Operações"). */
function normalizar(texto: string | null | undefined): string {
  return (texto ?? '').normalize('NFD').replace(/[̀-ͯ]/g, '').trim().toLowerCase();
}

function quantosAcentos(texto: string): number {
  return texto.normalize('NFD').length - texto.length;
}

const alfabetica = (a: string, b: string) => a.localeCompare(b, 'pt-BR', { sensitivity: 'base' });

/**
 * Nova trilha: POST /api/trilhas. Trilha existente: GET /api/trilhas/{id} e PUT /api/trilhas/{id}.
 * Os cargos disponíveis e as áreas vêm de GET /api/cargos.
 */
@Component({
  selector: 'app-trilha-form',
  imports: [FormsModule, RouterLink, Cabecalho, Erros],
  template: `
    <app-cabecalho [titulo]="titulo()" [caminho]="[{ rotulo: 'Cadastre uma trilha', link: '/trilhas' }, { rotulo: novo() ? 'Nova trilha' : 'Editar' }]">
      Monte a sequência de cargos, do cargo de entrada até o último. Cargos que não estão em nenhuma trilha aparecem em
      <a routerLink="/indicadores/cargos-sem-trilha">Cargos sem trilha</a>.
    </app-cabecalho>

    @if (trilha.error(); as e) {
      <app-erros [erros]="erros(e)" />
    }
    @if (cargos.error(); as e) {
      <app-erros [erros]="erros(e)" />
    }
    <app-erros [erros]="errosForm()" />

    @if (dados(); as d) {
      <form class="cartao formulario" (submit)="$event.preventDefault(); salvar()">
        <fieldset>
          <legend>Dados da trilha</legend>
          <div class="grade-campos">
            <label>Nome da trilha<input name="nome" [(ngModel)]="d.nome" maxlength="150" required /></label>
            <label>Área
              <select name="area" [(ngModel)]="d.area" [disabled]="!cargos.hasValue()">
                <option value="">{{ cargos.isLoading() ? 'Carregando áreas…' : 'Escolha uma área' }}</option>
                @for (a of areas(); track a) {
                  <option [value]="a">{{ a }}</option>
                }
              </select>
            </label>
          </div>
          <label>Descrição <span class="dica">Opcional. Explique em linguagem simples para quem é esta trilha.</span>
            <textarea name="descricao" rows="2" [(ngModel)]="d.descricao"></textarea>
          </label>
        </fieldset>

        <fieldset>
          <legend>Etapas da trilha</legend>
          <ol class="etapas" style="list-style: none; margin: 0; padding: 0">
            @if (portasDeEntrada().length > 0) {
              <li class="etapa etapa-novo etapa-entrada">
                <span class="etapa-ordem" aria-hidden="true">0</span>
                <div>
                  <div class="forte">{{ nomesPortas() }}</div>
                  <div class="etapa-salario">Entrada possível em todas as trilhas. Não precisa adicionar.</div>
                </div>
                <span class="badge">Porta de entrada</span>
              </li>
            }
            @for (e of etapas(); track e.cargoId; let i = $index, primeiro = $first, ultimo = $last) {
              <li class="etapa etapa-novo">
                <span class="etapa-ordem" aria-hidden="true">{{ i + 1 }}</span>
                <div>
                  <div class="forte">{{ e.titulo }}</div>
                  <div class="etapa-salario">Salário-base: {{ fmt.moeda(e.salarioBase) }}</div>
                  @if (avisoEtapa(i); as aviso) {
                    <div class="aviso-etapa">{{ aviso }}</div>
                  }
                </div>
                <div class="acoes-linha">
                  <button type="button" class="botao-icone" [disabled]="primeiro" (click)="mover(i, -1)"
                          [attr.aria-label]="'Subir ' + e.titulo">↑</button>
                  <button type="button" class="botao-icone" [disabled]="ultimo" (click)="mover(i, 1)"
                          [attr.aria-label]="'Descer ' + e.titulo">↓</button>
                  <button type="button" class="link-botao perigo" (click)="remover(i)">Remover</button>
                </div>
              </li>
            }
          </ol>
          @if (etapas().length === 0) {
            <p class="sem-dados">Nenhum cargo na trilha ainda. Adicione o primeiro cargo abaixo.</p>
          }

          <div class="combo-cargo">
            <label for="busca-cargo">Adicionar cargo ao fim da trilha</label>
            <input id="busca-cargo" type="text" placeholder="Buscar cargo" autocomplete="off"
                   role="combobox" aria-autocomplete="list" aria-controls="lista-cargos"
                   [attr.aria-expanded]="aberta()" [attr.aria-activedescendant]="aberta() && filtrados().length ? 'cargo-op-' + destaque() : null"
                   [disabled]="!cargos.hasValue()"
                   [value]="busca()"
                   (input)="digitar($any($event.target).value)"
                   (focus)="abrir()" (click)="abrir()" (blur)="fechar()"
                   (keydown)="teclado($event)" />
            @if (aberta()) {
              <ul id="lista-cargos" class="combo-lista" role="listbox" aria-label="Cargos">
                @for (c of filtrados(); track c.id; let i = $index) {
                  <li [id]="'cargo-op-' + i" role="option" [attr.aria-selected]="i === destaque()"
                      [class.destaque]="i === destaque()"
                      (mousedown)="$event.preventDefault()" (click)="adicionar(c)" (mouseenter)="destaque.set(i)">{{ c.titulo }}</li>
                } @empty {
                  <li class="combo-vazio">{{ busca() ? 'Nenhum cargo encontrado.' : 'Todos os cargos já estão na trilha.' }}</li>
                }
              </ul>
            }
          </div>
        </fieldset>

        <div class="rodape-form">
          <a class="link-acao" routerLink="/trilhas">Voltar à lista</a>
          <div class="botoes">
            <a class="botao botao-secundario" routerLink="/trilhas">Cancelar</a>
            <button type="submit" class="botao botao-primario" [disabled]="salvando()">Salvar trilha</button>
          </div>
        </div>
      </form>
    } @else if (trilha.isLoading()) {
      <p class="carregando">Carregando trilha…</p>
    }
  `,
})
export class TrilhaFormPagina {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly mensagens = inject(Mensagens);
  protected readonly fmt = fmt;
  protected readonly erros = errosDaApi;

  readonly id = input<string | undefined>();
  protected readonly trilhaId = computed(() => (this.id() ? Number(this.id()) : null));
  protected readonly novo = computed(() => this.trilhaId() === null);

  protected readonly trilha = rxResource<DetalheTrilha | null, number | null>({
    params: () => this.trilhaId(),
    stream: ({ params: id }) => (id === null ? of(null) : this.api.trilha(id)),
  });

  protected readonly cargos = rxResource({ stream: () => this.api.todosCargos() });

  /**
   * Áreas da lista suspensa: as dos cargos (e a da própria trilha), sem repetir a mesma área
   * escrita com e sem acento (fica a grafia acentuada), em ordem alfabética.
   */
  protected readonly areas = computed<string[]>(() => {
    const fontes = [
      ...(this.cargos.hasValue() ? this.cargos.value().map((c) => c.area) : []),
      this.trilha.hasValue() ? (this.trilha.value()?.area ?? null) : null,
    ];
    const porChave = new Map<string, string>();
    for (const area of fontes) {
      if (!area?.trim()) continue;
      const chave = normalizar(area);
      const atual = porChave.get(chave);
      if (!atual || quantosAcentos(area) > quantosAcentos(atual)) porChave.set(chave, area.trim());
    }
    return [...porChave.values()].sort(alfabetica);
  });

  protected readonly dados = linkedSignal<{ trilha: DetalheTrilha | null | undefined; areas: string[] }, DadosTrilha | null>({
    source: () => ({ trilha: this.trilha.hasValue() ? this.trilha.value() : undefined, areas: this.areas() }),
    computation: ({ trilha, areas }, anterior) => {
      if (trilha === undefined) return null;
      // Mantém o que já foi digitado; só troca a área pela grafia que está na lista.
      const base = anterior?.value ?? { nome: trilha?.nome ?? '', area: trilha?.area ?? '', descricao: trilha?.descricao ?? '' };
      const naLista = areas.find((a) => normalizar(a) === normalizar(base.area));
      return { ...base, area: naLista ?? base.area };
    },
  });

  protected readonly etapas = linkedSignal<Etapa[]>(() => {
    const t = this.trilha.hasValue() ? this.trilha.value() : null;
    return (t?.etapas ?? []).map((e) => ({ cargoId: e.cargoId, titulo: e.cargo ?? 'Cargo excluído', salarioBase: e.salarioBase }));
  });

  /** Jovem Aprendiz, Estagiário…: entram em toda trilha antes da etapa 1 (regra da API), na ordem de cadastro. */
  protected readonly portasDeEntrada = computed<Cargo[]>(() =>
    this.cargos.hasValue()
      ? this.cargos.value().filter((c) => c.portaDeEntrada && c.publicado).sort((a, b) => a.id - b.id)
      : [],
  );
  protected readonly nomesPortas = computed(() => this.portasDeEntrada().map((c) => c.titulo).join(' ou '));

  /** Cargos que podem virar etapa: fora da trilha e que não são porta de entrada, em ordem alfabética. */
  protected readonly disponiveis = computed<Cargo[]>(() => {
    if (!this.cargos.hasValue()) return [];
    const usados = new Set(this.etapas().map((e) => e.cargoId));
    return this.cargos
      .value()
      .filter((c) => !usados.has(c.id) && !c.portaDeEntrada)
      .sort((a, b) => alfabetica(a.titulo, b.titulo));
  });

  // ---- Busca de cargo (lista suspensa) ----
  protected readonly busca = signal('');
  protected readonly aberta = signal(false);
  protected readonly destaque = signal(0);
  protected readonly filtrados = computed(() => {
    const termo = normalizar(this.busca());
    return termo ? this.disponiveis().filter((c) => normalizar(c.titulo).includes(termo)) : this.disponiveis();
  });

  protected readonly titulo = computed(() => {
    if (this.novo()) return 'Cadastrar trilha';
    return this.trilha.hasValue() && this.trilha.value() ? `Editar trilha: ${this.trilha.value()!.nome}` : 'Editar trilha';
  });

  protected readonly salvando = signal(false);
  protected readonly errosForm = signal<string[]>([]);

  protected abrir(): void {
    this.aberta.set(true);
  }

  protected fechar(): void {
    this.aberta.set(false);
  }

  protected digitar(valor: string): void {
    this.busca.set(valor);
    this.destaque.set(0);
    this.aberta.set(true);
  }

  protected teclado(e: KeyboardEvent): void {
    const total = this.filtrados().length;
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
      e.preventDefault();
      if (!this.aberta()) return this.abrir();
      if (total === 0) return;
      const passo = e.key === 'ArrowDown' ? 1 : -1;
      this.destaque.update((i) => (i + passo + total) % total);
      document.getElementById('cargo-op-' + this.destaque())?.scrollIntoView({ block: 'nearest' });
    } else if (e.key === 'Enter') {
      e.preventDefault(); // não envia o formulário
      const cargo = this.filtrados()[this.destaque()];
      if (this.aberta() && cargo) this.adicionar(cargo);
    } else if (e.key === 'Escape') {
      this.fechar();
    }
  }

  protected adicionar(cargo: Cargo): void {
    this.etapas.update((lista) => [...lista, { cargoId: cargo.id, titulo: cargo.titulo, salarioBase: cargo.salarioBase }]);
    this.busca.set('');
    this.destaque.set(0);
    this.fechar();
  }

  /** Prévia da regra salarial (RN06); a API devolve os mesmos avisos ao salvar. */
  protected avisoEtapa(i: number): string | null {
    if (i === 0) return null;
    const origem = this.etapas()[i - 1];
    const destino = this.etapas()[i];
    if (origem.salarioBase == null || destino.salarioBase == null) return 'Sem salário-base para comparar com a etapa anterior.';
    if (destino.salarioBase < origem.salarioBase) return 'Salário-base menor que a etapa anterior: esse passo não aparecerá para o colaborador.';
    return null;
  }

  protected mover(i: number, direcao: -1 | 1): void {
    this.etapas.update((lista) => {
      const nova = [...lista];
      [nova[i], nova[i + direcao]] = [nova[i + direcao], nova[i]];
      return nova;
    });
  }

  protected remover(i: number): void {
    this.etapas.update((lista) => lista.filter((_, j) => j !== i));
  }

  protected salvar(): void {
    const d = this.dados();
    if (!d) return;
    const entrada = {
      nome: d.nome,
      area: d.area.trim() || null,
      descricao: d.descricao.trim() || null,
      cargosEmOrdem: this.etapas().map((e) => e.cargoId),
    };
    const id = this.trilhaId();
    this.salvando.set(true);
    this.errosForm.set([]);

    const pedido = id === null ? this.api.criarTrilha(entrada) : this.api.atualizarTrilha(id, entrada);
    pedido.subscribe({
      next: (res) => {
        this.mensagens.aposNavegar({ tipo: 'sucesso', texto: id === null ? 'Trilha cadastrada.' : 'Trilha atualizada.' });
        if (res.avisos?.length) {
          this.mensagens.aposNavegar({ tipo: 'aviso', texto: 'Atenção à regra salarial:', itens: res.avisos });
        }
        this.router.navigate(['/trilhas']);
      },
      error: (e) => {
        this.salvando.set(false);
        this.errosForm.set(errosDaApi(e));
      },
    });
  }
}
