import { Component, OnInit, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api } from '../api/api.service';
import { Cargo } from '../api/modelos';
import { Cabecalho } from '../compartilhado/cabecalho';
import { Erros } from '../compartilhado/erros';
import { errosDaApi, fmt } from '../compartilhado/formatos';
import { Mensagens } from '../compartilhado/mensagens';

const POR_PAGINA = 20;

/** GET /api/cargos?busca=&pagina=&itensPorPagina= e DELETE /api/cargos/{id} */
@Component({
  selector: 'app-cargos-lista',
  imports: [RouterLink, FormsModule, Cabecalho, Erros],
  template: `
    <app-cabecalho titulo="Cadastre um cargo" [caminho]="[{ rotulo: 'Cadastre um cargo' }]">
      Fichas de cargo mantidas pelo RH. Toda alteração vira uma revisão e só é publicada quando o RH Admin aprova.
    </app-cabecalho>

    <app-erros [erros]="errosAcao()" />
    @if (cargos.error(); as e) {
      <app-erros [erros]="erros(e)" />
    }

    <section class="cartao cartao-tabela">
      <div class="tabela-topo">
        <div>
          <h2>Cargos cadastrados</h2>
          @if (cargos.hasValue()) {
            <span class="contagem">{{ cargos.value().total }} cargos{{ buscaAtual() ? ' encontrados para "' + buscaAtual() + '"' : '' }}</span>
          }
        </div>
        <div class="filtros">
          <form (submit)="$event.preventDefault(); buscar()" role="search" class="filtros">
            <label class="visualmente-oculto" for="busca-cargo">Buscar por título ou área</label>
            <input id="busca-cargo" class="campo-busca" type="search" placeholder="Buscar por título ou área"
                   [(ngModel)]="termo" name="busca" />
            <button type="submit" class="botao botao-contorno">Buscar</button>
          </form>
          <a class="botao botao-primario" routerLink="/cargos/novo">Cadastrar cargo</a>
        </div>
      </div>

      <div class="tabela-rolagem">
        <table>
          <thead>
            <tr>
              <th>Cargo</th>
              <th>Área / setor</th>
              <th>CBO</th>
              <th class="direita">Salário-base</th>
              <th>Última atualização</th>
              <th>Situação</th>
              <th class="direita">Ações</th>
            </tr>
          </thead>
          <tbody>
            @if (cargos.isLoading() && !cargos.hasValue()) {
              <tr><td colspan="7" class="carregando">Carregando…</td></tr>
            } @else if (cargos.hasValue()) {
              @for (c of cargos.value().itens; track c.id) {
                <tr>
                  <td class="forte">
                    {{ c.titulo }}
                    @if (c.lideranca) {
                      <span class="badge">Liderança</span>
                    }
                    @if (c.portaDeEntrada) {
                      <span class="badge">Porta de entrada</span>
                    }
                  </td>
                  <td class="secundario">{{ c.area ?? 'Sem área' }}{{ c.setor ? ' · ' + c.setor : '' }}</td>
                  <td class="secundario">{{ c.cbo ?? '—' }}</td>
                  <td class="direita">{{ fmt.moeda(c.salarioBase) }}</td>
                  <td [class.texto-perigo]="!c.dataUltimaAtualizacao">{{ fmt.data(c.dataUltimaAtualizacao) }}</td>
                  <td>
                    @if (c.publicado) {
                      <span class="tag tag-info">Publicado</span>
                    } @else {
                      <span class="tag tag-alerta">Aguardando 1ª aprovação</span>
                    }
                  </td>
                  <td class="direita">
                    <span class="acoes-linha">
                      <a class="link-acao" [routerLink]="['/cargos', c.id]">Editar</a>
                      @if (confirmando() === c.id) {
                        <button type="button" class="link-botao perigo" [disabled]="excluindo()" (click)="excluir(c)">Confirmar exclusão</button>
                        <button type="button" class="link-botao" (click)="confirmando.set(null)">Cancelar</button>
                      } @else {
                        <button type="button" class="link-botao perigo" (click)="confirmando.set(c.id)">Excluir</button>
                      }
                    </span>
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="7" class="vazio">Nenhum cargo encontrado.</td></tr>
              }
            }
          </tbody>
        </table>
      </div>

      <div class="tabela-rodape">
        <span class="contagem">Página {{ paginaAtual() }} de {{ totalPaginas() }}</span>
        <nav class="paginacao" aria-label="Páginas">
          @for (p of paginas(); track p) {
            <button type="button" class="pagina" [class.ativo]="p === paginaAtual()"
                    [attr.aria-current]="p === paginaAtual() ? 'page' : null" [attr.aria-label]="'Página ' + p"
                    (click)="irPara(p)">{{ p }}</button>
          }
        </nav>
      </div>
    </section>
  `,
})
export class CargosListaPagina implements OnInit {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly mensagens = inject(Mensagens);
  protected readonly fmt = fmt;
  protected readonly erros = errosDaApi;

  readonly busca = input<string | undefined>();
  readonly pagina = input(1, { transform: (v: unknown) => numberAttribute(v, 1) });

  protected readonly buscaAtual = computed(() => this.busca()?.trim() || null);
  protected readonly paginaAtual = computed(() => Math.max(1, this.pagina()));
  protected termo = '';

  protected readonly cargos = rxResource({
    params: () => ({ busca: this.buscaAtual(), pagina: this.paginaAtual() }),
    stream: ({ params }) => this.api.cargos(params.busca, params.pagina, POR_PAGINA),
  });

  protected readonly totalPaginas = computed(() =>
    this.cargos.hasValue() ? Math.max(1, Math.ceil(this.cargos.value().total / POR_PAGINA)) : 1,
  );
  protected readonly paginas = computed(() => Array.from({ length: this.totalPaginas() }, (_, i) => i + 1));

  protected readonly confirmando = signal<number | null>(null);
  protected readonly excluindo = signal(false);
  protected readonly errosAcao = signal<string[]>([]);

  ngOnInit(): void {
    this.termo = this.buscaAtual() ?? '';
  }

  protected buscar(): void {
    this.router.navigate([], { queryParams: { busca: this.termo.trim() || null, pagina: null } });
  }

  protected irPara(pagina: number): void {
    this.router.navigate([], { queryParams: { pagina }, queryParamsHandling: 'merge' });
  }

  protected excluir(cargo: Cargo): void {
    this.excluindo.set(true);
    this.errosAcao.set([]);
    this.api.excluirCargo(cargo.id).subscribe({
      next: () => {
        this.excluindo.set(false);
        this.confirmando.set(null);
        this.mensagens.mostrar({ tipo: 'sucesso', texto: `Cargo "${cargo.titulo}" excluído.` });
        this.cargos.reload();
      },
      error: (e) => {
        this.excluindo.set(false);
        this.confirmando.set(null);
        this.errosAcao.set(errosDaApi(e));
      },
    });
  }
}
