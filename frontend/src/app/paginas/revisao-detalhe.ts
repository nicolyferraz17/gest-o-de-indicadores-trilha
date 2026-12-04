import { Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api } from '../api/api.service';
import { Cabecalho } from '../compartilhado/cabecalho';
import { Erros } from '../compartilhado/erros';
import { errosDaApi, fmt } from '../compartilhado/formatos';
import { Mensagens } from '../compartilhado/mensagens';

/** GET /api/revisoes/{id}, POST /api/revisoes/{id}/aprovar e POST /api/revisoes/{id}/reprovar */
@Component({
  selector: 'app-revisao-detalhe',
  imports: [RouterLink, FormsModule, Cabecalho, Erros],
  template: `
    <app-cabecalho [titulo]="titulo()" [caminho]="[{ rotulo: 'Cadastre uma trilha', link: '/trilhas' }, { rotulo: 'Revisões', link: '/revisoes' }, { rotulo: 'Detalhe' }]">
      Compare a ficha publicada com a versão proposta antes de aprovar.
    </app-cabecalho>

    @if (revisao.error(); as e) {
      <app-erros [erros]="erros(e)" />
    }
    <app-erros [erros]="errosAcao()" />

    @if (revisao.hasValue()) {
      @let r = revisao.value();
      <div class="cartao cartao-compacto meta-revisao">
        <span>Situação: <b>{{ fmt.status(r.status) }}</b></span>
        <span>Origem: <b>{{ fmt.origem(r.origem) }}</b></span>
        <span>Criada por: <b>{{ r.criadaPor }}</b> em {{ fmt.dataHora(r.criadaEm) }}</span>
        <span>Atualizada em: <b>{{ fmt.dataHora(r.atualizadaEm) }}</b></span>
        @if (r.decididaPor) {
          <span>Decidida por: <b>{{ r.decididaPor }}</b> em {{ fmt.dataHora(r.decididaEm) }}</span>
        }
        @if (r.motivo) {
          <span>Motivo: <b>{{ r.motivo }}</b></span>
        }
      </div>

      @if (r.status === 'Rascunho') {
        <div class="alerta alerta-info">
          Esta revisão ainda é um rascunho: quem editou não a enviou para aprovação. Você pode aprovar mesmo assim.
        </div>
      }

      <section class="cartao cartao-tabela">
        <div class="tabela-topo">
          <div>
            <h2>{{ r.cargoPublicado ? 'O que muda na ficha' : 'Ficha do cargo novo' }}</h2>
            <span class="contagem">{{ r.diferencas.length }} {{ r.diferencas.length === 1 ? 'campo' : 'campos' }} {{ r.cargoPublicado ? (r.diferencas.length === 1 ? 'alterado' : 'alterados') : (r.diferencas.length === 1 ? 'preenchido' : 'preenchidos') }}</span>
          </div>
          <a class="link-acao" [routerLink]="['/cargos', r.cargoId]">Editar a proposta</a>
        </div>
        <div class="tabela-rolagem">
          <table class="diferencas">
            <thead>
              <tr>
                <th style="width: 22%">Campo</th>
                @if (r.cargoPublicado) {
                  <th>Publicado hoje</th>
                }
                <th>Proposto</th>
              </tr>
            </thead>
            <tbody>
              @for (d of r.diferencas; track d.campo) {
                <tr>
                  <td class="forte">{{ d.campo }}</td>
                  @if (r.cargoPublicado) {
                    <td class="antes">{{ d.atual ?? '(vazio)' }}</td>
                  }
                  <td>{{ d.proposto ?? '(vazio)' }}</td>
                </tr>
              } @empty {
                <tr><td colspan="3" class="vazio">Nenhuma diferença em relação à ficha publicada.</td></tr>
              }
            </tbody>
          </table>
        </div>

        @if (r.status === 'Rascunho' || r.status === 'AguardandoAprovacao') {
          <div class="rodape-form">
            <div class="motivo" style="flex: 1 1 320px">
              @if (reprovando()) {
                <label for="motivo" class="forte">Motivo da reprovação</label>
                <textarea id="motivo" rows="3" [(ngModel)]="motivo" name="motivo"
                          placeholder="Explique o que precisa mudar. Quem editou verá este texto."></textarea>
              }
            </div>
            <div class="botoes">
              @if (reprovando()) {
                <button type="button" class="botao botao-secundario" [disabled]="enviando()" (click)="reprovando.set(false)">Cancelar</button>
                <button type="button" class="botao botao-contorno" [disabled]="enviando()" (click)="reprovar()">Confirmar reprovação</button>
              } @else {
                <button type="button" class="botao botao-contorno" [disabled]="enviando()" (click)="reprovando.set(true)">Reprovar</button>
                <button type="button" class="botao botao-primario" [disabled]="enviando()" (click)="aprovar()">Aprovar e publicar</button>
              }
            </div>
          </div>
        }
      </section>
    } @else if (revisao.isLoading()) {
      <p class="carregando">Carregando revisão…</p>
    }
  `,
})
export class RevisaoDetalhePagina {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly mensagens = inject(Mensagens);
  protected readonly fmt = fmt;
  protected readonly erros = errosDaApi;

  readonly id = input.required<string>();

  protected readonly revisao = rxResource({
    params: () => Number(this.id()),
    stream: ({ params: id }) => this.api.revisao(id),
  });

  protected readonly titulo = computed(() =>
    this.revisao.hasValue() ? `Revisão: ${this.revisao.value().cargo ?? 'cargo excluído'}` : 'Revisão',
  );

  protected readonly enviando = signal(false);
  protected readonly reprovando = signal(false);
  protected readonly errosAcao = signal<string[]>([]);
  protected motivo = '';

  protected aprovar(): void {
    this.decidir(this.api.aprovarRevisao(Number(this.id())), 'Revisão aprovada. A ficha foi publicada.');
  }

  protected reprovar(): void {
    if (!this.motivo.trim()) {
      this.errosAcao.set(['Informe o motivo da reprovação.']);
      return;
    }
    this.decidir(this.api.reprovarRevisao(Number(this.id()), this.motivo.trim()), 'Revisão reprovada. A ficha publicada não mudou.');
  }

  private decidir(pedido: ReturnType<Api['aprovarRevisao']>, sucesso: string): void {
    this.enviando.set(true);
    this.errosAcao.set([]);
    pedido.subscribe({
      next: () => {
        this.mensagens.aposNavegar({ tipo: 'sucesso', texto: sucesso });
        this.router.navigate(['/revisoes']);
      },
      error: (e) => {
        this.enviando.set(false);
        this.errosAcao.set(errosDaApi(e));
      },
    });
  }
}
