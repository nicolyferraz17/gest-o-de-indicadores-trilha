import { Component, computed, inject, input, numberAttribute } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { Api } from '../api/api.service';
import { ResumoAcoes, TagAcao } from '../api/modelos';
import { Cabecalho } from '../compartilhado/cabecalho';
import { Erros } from '../compartilhado/erros';
import { errosDaApi, fmt } from '../compartilhado/formatos';

const TAGS: TagAcao[] = ['SemTrilha', 'CadastroIncompleto', 'Desatualizado'];

/** GET /api/acoes-necessarias?tag=&pagina=&itensPorPagina= */
@Component({
  selector: 'app-acoes-necessarias',
  imports: [RouterLink, Cabecalho, Erros],
  template: `
    <app-cabecalho titulo="Ações necessárias" [caminho]="[{ rotulo: 'Indicadores', link: '/indicadores' }, { rotulo: 'Ações necessárias' }]">
      Cargos que precisam de uma ação do RH. Um cargo pode ter mais de uma tag.
    </app-cabecalho>

    <div class="legenda">
      <div class="cartao cartao-compacto">
        <span class="tag tag-info">Cargo sem trilha vinculada</span>
        <span>Pendência de construção de trilha: o cargo está cadastrado, mas ainda não existe trilha para ele. Construa a trilha em Cadastre uma trilha.</span>
      </div>
      <div class="cartao cartao-compacto">
        <span class="tag tag-alerta">Cadastro incompleto</span>
        <span>Falta área, setor, CBO, competências ou algum campo da ficha. Complete o cadastro do cargo.</span>
      </div>
      <div class="cartao cartao-compacto">
        <span class="tag tag-perigo">Desatualizado</span>
        <span>Última atualização há mais de 12 meses ou sem data registrada. Revise a ficha.</span>
      </div>
    </div>

    @if (pagina.error(); as e) {
      <app-erros [erros]="erros(e)" />
    }

    <section class="cartao cartao-tabela">
      <div class="tabela-topo">
        <div>
          <h2>Cargos com ações pendentes</h2>
          @if (pagina.hasValue()) {
            <span class="contagem">Mostrando {{ pagina.value().itens.length }} de {{ pagina.value().totalFiltrado }} itens</span>
          }
        </div>
        <div class="filtros" role="group" aria-label="Filtrar por tag">
          <button type="button" class="botao-filtro" [class.ativo]="!tagAtual()" [attr.aria-pressed]="!tagAtual()" (click)="filtrar(null)">
            Todas ({{ contagem(null) }})
          </button>
          @for (t of tags; track t) {
            <button type="button" class="botao-filtro" [class.ativo]="tagAtual() === t" [attr.aria-pressed]="tagAtual() === t" (click)="filtrar(t)">
              {{ fmt.tag(t) }} ({{ contagem(t) }})
            </button>
          }
        </div>
      </div>

      <div class="tabela-rolagem">
        <table>
          <thead>
            <tr>
              <th>Cargo</th>
              <th>Área</th>
              <th>Última atualização</th>
              <th>Ações necessárias</th>
              <th class="direita">Ação</th>
            </tr>
          </thead>
          <tbody>
            @if (pagina.isLoading() && !pagina.hasValue()) {
              <tr><td colspan="5" class="carregando">Carregando…</td></tr>
            } @else if (pagina.hasValue()) {
              @for (item of pagina.value().itens; track item.cargoId) {
                <tr>
                  <td class="forte">{{ item.cargo }}</td>
                  <td class="secundario">{{ item.area ?? 'Sem área' }}</td>
                  <td [class.texto-perigo]="!item.dataUltimaAtualizacao">{{ fmt.data(item.dataUltimaAtualizacao) }}</td>
                  <td>
                    <div class="tags">
                      @for (t of item.tags; track t) {
                        <span [class]="fmt.classeTag(t)"
                              [attr.title]="t === 'CadastroIncompleto' ? 'Falta: ' + item.camposFaltantes.join(', ') : null">{{ fmt.tag(t) }}</span>
                      }
                      @if (item.revisaoEmAndamento; as st) {
                        <span class="badge">Revisão: {{ fmt.status(st) }}</span>
                      }
                    </div>
                  </td>
                  <td class="direita">
                    <a class="link-acao" [routerLink]="['/cargos', item.cargoId]"
                       [queryParams]="{ origem: 'acoes', tag: tagAtual(), pagina: pagina.value().pagina }">Revisar cargo</a>
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="5" class="vazio">Nenhum cargo com esta tag.</td></tr>
              }
            }
          </tbody>
        </table>
      </div>

      <div class="tabela-rodape">
        <a routerLink="/indicadores" class="link-acao">Voltar aos indicadores</a>
        @if (pagina.hasValue()) {
          <nav class="paginacao" aria-label="Páginas">
            @for (p of paginas(); track p) {
              <button type="button" class="pagina" [class.ativo]="p === pagina.value().pagina"
                      [attr.aria-current]="p === pagina.value().pagina ? 'page' : null"
                      [attr.aria-label]="'Página ' + p" (click)="irPara(p)">{{ p }}</button>
            }
          </nav>
        }
      </div>
    </section>
  `,
})
export class AcoesNecessariasPagina {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  protected readonly fmt = fmt;
  protected readonly erros = errosDaApi;
  protected readonly tags = TAGS;

  /** Query params (?tag=&pagina=), ligados pelo roteador. */
  readonly tag = input<string | undefined>();
  readonly paginaAtual = input(1, { alias: 'pagina', transform: (v: unknown) => numberAttribute(v, 1) });

  protected readonly tagAtual = computed(() => (TAGS.includes(this.tag() as TagAcao) ? (this.tag() as TagAcao) : null));

  protected readonly pagina = rxResource({
    params: () => ({ tag: this.tagAtual(), pagina: this.paginaAtual() }),
    stream: ({ params }) => this.api.acoesNecessarias(params.tag, params.pagina, 10),
  });

  protected readonly paginas = computed(() =>
    this.pagina.hasValue() ? Array.from({ length: this.pagina.value().totalPaginas }, (_, i) => i + 1) : [],
  );

  protected contagem(tag: TagAcao | null): number | string {
    if (!this.pagina.hasValue()) return '…';
    const r: ResumoAcoes = this.pagina.value().resumo;
    return tag === null ? r.totalCargos : { SemTrilha: r.semTrilha, CadastroIncompleto: r.cadastroIncompleto, Desatualizado: r.desatualizado }[tag];
  }

  protected filtrar(tag: TagAcao | null): void {
    this.router.navigate([], { queryParams: { tag, pagina: null } });
  }

  protected irPara(pagina: number): void {
    this.router.navigate([], { queryParams: { pagina }, queryParamsHandling: 'merge' });
  }
}
