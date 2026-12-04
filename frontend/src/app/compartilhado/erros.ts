import { Component, input } from '@angular/core';

/** Lista de erros no topo da tela. */
@Component({
  selector: 'app-erros',
  template: `
    @if (erros().length > 0) {
      <div class="alerta alerta-erro" role="alert">
        Não foi possível carregar os indicadores:
        <ul>
          @for (e of erros(); track $index) {
            <li>{{ e }}</li>
          }
        </ul>
      </div>
    }
  `,
})
export class Erros {
  readonly erros = input<string[]>([]);
}
