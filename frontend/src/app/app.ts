import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { Mensagens } from './compartilhado/mensagens';

interface ItemMenu {
  rotulo: string;
  link: string | null;
  icone: string;
  /** Telas que deixam o item destacado (as que não estão no menu ficam sob o item de onde são abertas). */
  telas: string[];
}

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink],
  templateUrl: './app.html',
})
export class App {
  protected readonly mensagens = inject(Mensagens);
  private readonly router = inject(Router);

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((e) => e instanceof NavigationEnd),
      map((e) => e.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );

  // Link nulo = tela do colaborador, fora do escopo deste projeto por enquanto.
  protected readonly menu: ItemMenu[] = [
    { rotulo: 'Perfil', link: null, telas: [], icone: 'M12 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM4 21c0-4 4-6 8-6s8 2 8 6' },
    { rotulo: 'Possíveis trilhas', link: null, telas: [], icone: 'M6 20c0-6 12-4 12-10a4 4 0 0 0-8 0' },
    {
      rotulo: 'Cadastre um cargo',
      link: '/cargos',
      telas: ['/cargos'],
      icone: 'M3 9a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2zM9 7V5a2 2 0 0 1 2-2h2a2 2 0 0 1 2 2v2',
    },
    {
      rotulo: 'Cadastre uma trilha',
      link: '/trilhas',
      telas: ['/trilhas', '/revisoes'],
      icone: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18zM12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6z',
    },
    {
      rotulo: 'Indicadores',
      link: '/indicadores',
      telas: ['/indicadores', '/acoes-necessarias'],
      icone: 'M5 20V12M12 20V5M19 20v-6',
    },
  ];

  protected ativo(item: ItemMenu): boolean {
    const caminho = this.url().split(/[?#]/)[0];
    return item.telas.some((t) => caminho === t || caminho.startsWith(t + '/'));
  }
}
