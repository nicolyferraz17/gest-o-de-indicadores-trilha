import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { Api } from '../api/api.service';
import { ItemTrilha } from '../api/modelos';
import { Cabecalho } from '../compartilhado/cabecalho';
import { Erros } from '../compartilhado/erros';
import { errosDaApi } from '../compartilhado/formatos';
import { Mensagens } from '../compartilhado/mensagens';

/** GET /api/trilhas?busca= e DELETE /api/trilhas/{id} */
@Component({
  selector: 'app-trilhas-lista',
  imports: [RouterLink, FormsModule, Cabecalho, Erros],
  template: `
    <app-cabecalho titulo="Cadastre uma trilha" [caminho]="[{ rotulo: 'Cadastre uma trilha' }]">
      Trilhas de carreira: a sequência de cargos que o colaborador pode seguir.
    </app-cabecalho>

    <div class="legenda">
      <div class="cartao cartao-compacto">
        <span class="kpi-rotulo">Revisões aguardando aprovação</span>
        <span class="kpi-valor">{{ aguardando.hasValue() ? aguardando.value() : '…' }}</span>
        <span>Fichas alteradas que só aparecem para o colaborador depois da aprovação.</span>
        <a class="botao botao-primario botao-kpi" routerLink="/revisoes">Revisões</a>
      </div>
      <div class="cartao cartao-compacto">
        <span class="kpi-rotulo">Cargos sem trilha vinculada</span>
        <span class="kpi-valor">{{ resumo.hasValue() ? resumo.value().semTrilha : '…' }}</span>
        <span>Cargos cadastrados que ainda não estão em nenhuma trilha.</span>
        <a class="botao botao-contorno botao-kpi" routerLink="/indicadores/cargos-sem-trilha">Ver cargos sem trilha</a>
      </div>
    </div>

    <app-erros [erros]="errosAcao()" />
    @if (trilhas.error(); as e) {
      <app-erros [erros]="erros(e)" />
    }

    <section class="cartao cartao-tabela">
      <div class="tabela-topo">
        <div>
          <h2>Trilhas cadastradas</h2>
          @if (trilhas.hasValue()) {
            <span class="contagem">{{ trilhas.value().length }} trilhas{{ buscaAtual() ? ' encontradas para "' + buscaAtual() + '"' : '' }}</span>
          }
        </div>
        <div class="filtros">
          <form (submit)="$event.preventDefault(); buscar()" role="search" class="filtros">
            <label class="visualmente-oculto" for="busca-trilha">Buscar por nome ou área</label>
            <input id="busca-trilha" class="campo-busca" type="search" placeholder="Buscar por nome ou área"
                   [(ngModel)]="termo" name="busca" />
            <button type="submit" class="botao botao-contorno">Buscar</button>
          </form>
          <a class="botao botao-primario" routerLink="/trilhas/nova">Cadastrar trilha</a>
        </div>
      </div>

      <div class="tabela-rolagem">
        <table>
          <thead>
            <tr>
              <th>Trilha</th>
              <th>Área</th>
              <th class="direita">Cargos</th>
              <th class="direita">Colaboradores</th>
              <th class="direita">Ações</th>
            </tr>
          </thead>
          <tbody>
            @if (trilhas.isLoading() && !trilhas.hasValue()) {
              <tr><td colspan="5" class="carregando">Carregando…</td></tr>
            } @else if (trilhas.hasValue()) {
              @for (t of trilhas.value(); track t.id) {
                <tr>
                  <td>
                    <div class="forte">{{ t.nome }}</div>
                    <div class="caminho">{{ t.caminho }}</div>
                  </td>
                  <td class="secundario">{{ t.area ?? 'Sem área' }}</td>
                  <td class="direita">{{ t.quantidadeCargos }}</td>
                  <td class="direita">{{ t.colaboradores }}</td>
                  <td class="direita">
                    <span class="acoes-linha">
                      <a class="link-acao" [routerLink]="['/trilhas', t.id]">Editar</a>
                      @if (confirmando() === t.id) {
                        <button type="button" class="link-botao perigo" [disabled]="excluindo()" (click)="excluir(t)">Confirmar exclusão</button>
                        <button type="button" class="link-botao" (click)="confirmando.set(null)">Cancelar</button>
                      } @else {
                        <button type="button" class="link-botao perigo" (click)="confirmando.set(t.id)">Excluir</button>
                      }
                    </span>
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="5" class="vazio">Nenhuma trilha encontrada.</td></tr>
              }
            }
          </tbody>
        </table>
      </div>
    </section>
  `,
})
export class TrilhasListaPagina implements OnInit {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly mensagens = inject(Mensagens);
  protected readonly erros = errosDaApi;

  readonly busca = input<string | undefined>();
  protected readonly buscaAtual = computed(() => this.busca()?.trim() || null);
  protected termo = '';

  protected readonly trilhas = rxResource({
    params: () => this.buscaAtual(),
    stream: ({ params }) => this.api.trilhas(params),
  });

  /** GET /api/revisoes (só as que aguardam aprovação) e GET /api/acoes-necessarias/resumo */
  protected readonly aguardando = rxResource({
    stream: () => this.api.revisoes().pipe(map((r) => r.filter((x) => x.status === 'AguardandoAprovacao').length)),
  });
  protected readonly resumo = rxResource({ stream: () => this.api.resumoAcoes() });

  protected readonly confirmando = signal<number | null>(null);
  protected readonly excluindo = signal(false);
  protected readonly errosAcao = signal<string[]>([]);

  ngOnInit(): void {
    this.termo = this.buscaAtual() ?? '';
  }

  protected buscar(): void {
    this.router.navigate([], { queryParams: { busca: this.termo.trim() || null } });
  }

  protected excluir(trilha: ItemTrilha): void {
    this.excluindo.set(true);
    this.errosAcao.set([]);
    this.api.excluirTrilha(trilha.id).subscribe({
      next: () => {
        this.excluindo.set(false);
        this.confirmando.set(null);
        this.mensagens.mostrar({ tipo: 'sucesso', texto: `Trilha "${trilha.nome}" excluída.` });
        this.trilhas.reload();
      },
      error: (e) => {
        this.excluindo.set(false);
        this.confirmando.set(null);
        this.errosAcao.set(errosDaApi(e));
      },
    });
  }
}
