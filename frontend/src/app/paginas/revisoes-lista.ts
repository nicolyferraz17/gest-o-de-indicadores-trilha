import { Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Api } from '../api/api.service';
import { Cabecalho } from '../compartilhado/cabecalho';
import { Erros } from '../compartilhado/erros';
import { errosDaApi, fmt } from '../compartilhado/formatos';

/** GET /api/revisoes */
@Component({
  selector: 'app-revisoes-lista',
  imports: [RouterLink, Cabecalho, Erros],
  template: `
    <app-cabecalho titulo="Revisões de cargo" [caminho]="[{ rotulo: 'Cadastre uma trilha', link: '/trilhas' }, { rotulo: 'Revisões' }]">
      Alterações em andamento nas fichas de cargo. A ficha publicada só muda quando o RH Admin aprova.
    </app-cabecalho>

    @if (revisoes.error(); as e) {
      <app-erros [erros]="erros(e)" />
    }

    <section class="cartao cartao-tabela">
      <div class="tabela-topo">
        <div>
          <h2>Revisões em andamento</h2>
          @if (revisoes.hasValue()) {
            <span class="contagem">{{ revisoes.value().length }} revisões</span>
          }
        </div>
      </div>
      <div class="tabela-rolagem">
        <table>
          <thead>
            <tr>
              <th>Cargo</th>
              <th>Situação</th>
              <th>Origem</th>
              <th>Criada por</th>
              <th>Atualizada em</th>
              <th class="direita">Ação</th>
            </tr>
          </thead>
          <tbody>
            @if (revisoes.isLoading()) {
              <tr><td colspan="6" class="carregando">Carregando…</td></tr>
            } @else if (revisoes.hasValue()) {
              @for (r of revisoes.value(); track r.id) {
                <tr>
                  <td class="forte">{{ r.cargo ?? 'Cargo excluído' }}</td>
                  <td>
                    <span [class]="r.status === 'AguardandoAprovacao' ? 'tag tag-alerta' : 'tag tag-info'">{{ fmt.status(r.status) }}</span>
                  </td>
                  <td class="secundario">{{ fmt.origem(r.origem) }}</td>
                  <td class="secundario">{{ r.criadaPor }}</td>
                  <td>{{ fmt.dataHora(r.atualizadaEm) }}</td>
                  <td class="direita">
                    <a class="link-acao" [routerLink]="['/revisoes', r.id]">
                      {{ r.status === 'AguardandoAprovacao' ? 'Analisar' : 'Ver' }}
                    </a>
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="6" class="vazio">Nenhuma revisão em andamento.</td></tr>
              }
            }
          </tbody>
        </table>
      </div>
    </section>
  `,
})
export class RevisoesListaPagina {
  private readonly api = inject(Api);
  protected readonly revisoes = rxResource({ stream: () => this.api.revisoes() });
  protected readonly fmt = fmt;
  protected readonly erros = errosDaApi;
}
