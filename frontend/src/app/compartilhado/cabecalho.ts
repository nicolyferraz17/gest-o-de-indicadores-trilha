import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

export interface Migalha {
  rotulo: string;
  link?: string;
}

/** Breadcrumb, título com o selo "Perfil RH" e subtítulo de cada tela. */
@Component({
  selector: 'app-cabecalho',
  imports: [RouterLink],
  template: `
    <div class="cabecalho">
      <nav class="breadcrumb" aria-label="Caminho">
        <a routerLink="/indicadores">Início</a>
        @for (m of caminho(); track m.rotulo) {
          /
          @if (m.link) {
            <a [routerLink]="m.link">{{ m.rotulo }}</a>
          } @else {
            {{ m.rotulo }}
          }
        }
      </nav>
      <div class="titulo-linha">
        <h1>{{ titulo() }}</h1>
        <span class="badge">Perfil RH</span>
      </div>
      <p class="subtitulo"><ng-content /></p>
    </div>
  `,
})
export class Cabecalho {
  readonly titulo = input.required<string>();
  readonly caminho = input<Migalha[]>([]);
}
