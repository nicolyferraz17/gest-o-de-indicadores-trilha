import { Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Api } from '../api/api.service';
import { Cabecalho } from '../compartilhado/cabecalho';
import { Erros } from '../compartilhado/erros';
import { errosDaApi } from '../compartilhado/formatos';

/** GET /api/indicadores/cargos-sem-trilha */
@Component({
  selector: 'app-cargos-sem-trilha',
  imports: [RouterLink, Cabecalho, Erros],
  template: `
    <app-cabecalho titulo="Cargos sem trilha" [caminho]="[{ rotulo: 'Indicadores', link: '/indicadores' }, { rotulo: 'Cargos sem trilha' }]">
      Cargos publicados que ainda não aparecem em nenhuma trilha ativa. Monte a trilha em
      <a routerLink="/trilhas/nova">Cadastre uma trilha</a>.
    </app-cabecalho>

    @if (cargos.error(); as e) {
      <app-erros [erros]="erros(e)" />
    }

    <section class="cartao cartao-tabela">
      <div class="tabela-topo">
        <div>
          <h2>Pendência de construção de trilha</h2>
          @if (cargos.hasValue()) {
            <span class="contagem">{{ cargos.value().length }} cargos</span>
          }
        </div>
        <a class="botao botao-primario" routerLink="/trilhas/nova">Cadastrar trilha</a>
      </div>
      <div class="tabela-rolagem">
        <table>
          <thead>
            <tr>
              <th>Cargo</th>
              <th>Área</th>
              <th>Setor</th>
              <th class="direita">Colaboradores no cargo</th>
              <th class="direita">Ação</th>
            </tr>
          </thead>
          <tbody>
            @if (cargos.isLoading()) {
              <tr><td colspan="5" class="carregando">Carregando…</td></tr>
            } @else if (cargos.hasValue()) {
              @for (c of cargos.value(); track c.id) {
                <tr>
                  <td class="forte">{{ c.titulo }}</td>
                  <td class="secundario">{{ c.area ?? 'Sem área' }}</td>
                  <td class="secundario">{{ c.setor ?? 'Sem setor' }}</td>
                  <td class="direita">{{ c.colaboradores }}</td>
                  <td class="direita"><a class="link-acao" [routerLink]="['/cargos', c.id]">Ver ficha</a></td>
                </tr>
              } @empty {
                <tr><td colspan="5" class="vazio">Todos os cargos publicados estão em alguma trilha.</td></tr>
              }
            }
          </tbody>
        </table>
      </div>
      <div class="tabela-rodape"><a routerLink="/indicadores" class="link-acao">Voltar aos indicadores</a></div>
    </section>
  `,
})
export class CargosSemTrilhaPagina {
  private readonly api = inject(Api);
  protected readonly cargos = rxResource({ stream: () => this.api.cargosSemTrilha() });
  protected readonly erros = errosDaApi;
}
