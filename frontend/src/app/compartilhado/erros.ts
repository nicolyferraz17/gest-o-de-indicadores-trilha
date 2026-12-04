import { Component, input } from '@angular/core';

/** Lista de erros no topo de um formulário (equivalente ao _Erros.cshtml). */
@Component({
  selector: 'app-erros',
  template: `
    @if (erros().length > 0) {
      <div class="alerta alerta-erro" role="alert">
        Corrija antes de continuar:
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
