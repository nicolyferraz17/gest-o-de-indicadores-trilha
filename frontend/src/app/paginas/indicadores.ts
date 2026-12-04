import { NgTemplateOutlet } from '@angular/common';
import { Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Api } from '../api/api.service';
import { ContagemPorItem } from '../api/modelos';
import { Cabecalho } from '../compartilhado/cabecalho';
import { Erros } from '../compartilhado/erros';
import { errosDaApi, fmt } from '../compartilhado/formatos';

/** GET /api/indicadores */
@Component({
  selector: 'app-indicadores',
  imports: [RouterLink, NgTemplateOutlet, Cabecalho, Erros],
  template: `
    <app-cabecalho titulo="Indicadores" [caminho]="[{ rotulo: 'Indicadores' }]">
      Visão geral das trilhas e dos cargos cadastrados, e do que precisa de ação do RH.
    </app-cabecalho>

    @if (painel.error(); as e) {
      <app-erros [erros]="erros(e)" />
    } @else if (painel.hasValue()) {
      @let p = painel.value();
      <div class="kpis">
        <a class="cartao kpi kpi-link" routerLink="/trilhas">
          <span class="kpi-rotulo">Trilhas cadastradas</span>
          <span class="kpi-valor">{{ p.trilhasCadastradas }}</span>
          <span class="kpi-detalhe"><b>{{ p.colaboradoresEmTrilhas }}</b> colaboradores em trilhas</span>
        </a>
        <a class="cartao kpi kpi-link" routerLink="/indicadores/cargos-sem-trilha">
          <span class="kpi-rotulo">Cargos sem trilha</span>
          <span class="kpi-valor">{{ p.cargosSemTrilha }}</span>
          <span class="kpi-detalhe"><b>{{ p.colaboradoresEmCargosSemTrilha }}</b> colaboradores nesses cargos</span>
        </a>
        <a class="cartao kpi kpi-link" routerLink="/cargos">
          <span class="kpi-rotulo">Cargos cadastrados</span>
          <span class="kpi-valor">{{ p.cargosCadastrados }}</span>
          <span class="kpi-detalhe"><b>{{ p.colaboradoresEmCargos }}</b> colaboradores com cargo</span>
        </a>
        <a class="cartao kpi kpi-link" routerLink="/acoes-necessarias">
          <span class="kpi-rotulo">Ações necessárias</span>
          <span class="kpi-valor">{{ p.acoes.totalCargos }} <small>cargos</small></span>
          <div class="tags">
            <span class="tag tag-info">Cargo sem trilha vinculada {{ p.acoes.semTrilha }}</span>
            <span class="tag tag-alerta">Cadastro incompleto {{ p.acoes.cadastroIncompleto }}</span>
            <span class="tag tag-perigo">Desatualizado {{ p.acoes.desatualizado }}</span>
          </div>
        </a>
      </div>

      <div class="duas-colunas">
        <ng-container
          *ngTemplateOutlet="barras; context: { titulo: 'Colaboradores por trilha', detalhe: 'Inscritos em cada trilha ativa.', itens: p.colaboradoresPorTrilha, escura: false }" />
        <ng-container
          *ngTemplateOutlet="barras; context: { titulo: 'Colaboradores por cargo', detalhe: 'Os 10 cargos com mais colaboradores.', itens: p.colaboradoresPorCargo, escura: true }" />
        <ng-container
          *ngTemplateOutlet="barras; context: { titulo: 'Cargos mais vistos', detalhe: 'Fichas abertas nos últimos ' + p.diasCargosMaisVistos + ' dias.', itens: p.cargosMaisVistos, escura: false }" />
        <ng-container
          *ngTemplateOutlet="barras; context: { titulo: 'Cargos mais favoritados', detalhe: 'Cargos marcados como destino de interesse.', itens: p.cargosMaisFavoritados, escura: true }" />
      </div>
    } @else {
      <p class="carregando">Carregando indicadores…</p>
    }

    <ng-template #barras let-titulo="titulo" let-detalhe="detalhe" let-itens="itens" let-escura="escura">
      <section class="cartao cartao-secao">
        <header>
          <h2>{{ titulo }}</h2>
          <p>{{ detalhe }}</p>
        </header>
        @if (itens.length === 0) {
          <p class="sem-dados">Sem dados ainda.</p>
        } @else {
          <div class="barras">
            @for (i of itens; track i.id) {
              <div class="barra-linha">
                <span class="nome" [title]="i.nome">{{ i.nome }}</span>
                <span class="barra-trilho"><span class="barra" [class.escura]="escura" [style.width]="largura(i, itens)" style="display:block"></span></span>
                <span class="valor">{{ i.quantidade }}</span>
              </div>
            }
          </div>
        }
      </section>
    </ng-template>
  `,
})
export class IndicadoresPagina {
  private readonly api = inject(Api);
  protected readonly painel = rxResource({ stream: () => this.api.indicadores() });
  protected readonly erros = errosDaApi;

  protected largura(item: ContagemPorItem, itens: ContagemPorItem[]): string {
    return fmt.largura(item.quantidade, Math.max(...itens.map((i) => i.quantidade)));
  }
}
