import { Injectable, inject, signal } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';

export interface Mensagem {
  tipo: 'sucesso' | 'aviso';
  texto: string;
  itens?: string[];
}

/** Mensagem de retorno que sobrevive a uma navegação (como o TempData das telas Razor). */
@Injectable({ providedIn: 'root' })
export class Mensagens {
  private pendente: Mensagem[] = [];
  readonly atuais = signal<Mensagem[]>([]);

  constructor() {
    inject(Router)
      .events.pipe(filter((e) => e instanceof NavigationEnd))
      .subscribe(() => {
        this.atuais.set(this.pendente);
        this.pendente = [];
      });
  }

  /** Mostra na próxima tela. */
  aposNavegar(...mensagens: Mensagem[]): void {
    this.pendente.push(...mensagens);
  }

  /** Mostra na tela atual. */
  mostrar(...mensagens: Mensagem[]): void {
    this.atuais.set(mensagens);
  }
}
