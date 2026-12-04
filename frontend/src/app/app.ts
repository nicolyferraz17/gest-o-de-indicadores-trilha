import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/** Casca mínima para rodar o módulo isolado; o menu e o layout vêm do repositório principal. */
@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: `<main class="conteudo"><router-outlet /></main>`,
})
export class App {}
