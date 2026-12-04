import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, forkJoin, map, of, switchMap } from 'rxjs';
import {
  Cargo,
  CargoSemTrilha,
  DadosCargo,
  DetalheRevisao,
  DetalheTrilha,
  ItemRevisao,
  ItemTrilha,
  PaginaAcoes,
  PaginaCargos,
  PainelIndicadores,
  ResumoAcoes,
  TagAcao,
  TrilhaEntrada,
} from './modelos';

/** Um método por endpoint da API do perfil RH. Em desenvolvimento, /api passa pelo proxy (proxy.conf.json). */
@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);
  private readonly base = '/api';

  // ---- Indicadores ----
  indicadores(): Observable<PainelIndicadores> {
    return this.http.get<PainelIndicadores>(`${this.base}/indicadores`);
  }

  cargosSemTrilha(): Observable<CargoSemTrilha[]> {
    return this.http.get<CargoSemTrilha[]>(`${this.base}/indicadores/cargos-sem-trilha`);
  }

  // ---- Ações necessárias ----
  acoesNecessarias(tag: TagAcao | null, pagina = 1, itensPorPagina = 10): Observable<PaginaAcoes> {
    let params = new HttpParams().set('pagina', pagina).set('itensPorPagina', itensPorPagina);
    if (tag) params = params.set('tag', tag);
    return this.http.get<PaginaAcoes>(`${this.base}/acoes-necessarias`, { params });
  }

  resumoAcoes(): Observable<ResumoAcoes> {
    return this.http.get<ResumoAcoes>(`${this.base}/acoes-necessarias/resumo`);
  }

  // ---- Cargos ----
  cargos(busca: string | null, pagina = 1, itensPorPagina = 20): Observable<PaginaCargos> {
    let params = new HttpParams().set('pagina', pagina).set('itensPorPagina', itensPorPagina);
    if (busca?.trim()) params = params.set('busca', busca.trim());
    return this.http.get<PaginaCargos>(`${this.base}/cargos`, { params });
  }

  /** Todos os cargos ativos (a API devolve no máximo 100 por página). */
  todosCargos(): Observable<Cargo[]> {
    const tamanho = 100;
    return this.cargos(null, 1, tamanho).pipe(
      switchMap((primeira) => {
        const paginas = Math.ceil(primeira.total / tamanho);
        if (paginas <= 1) return of(primeira.itens);
        const resto = Array.from({ length: paginas - 1 }, (_, i) => this.cargos(null, i + 2, tamanho));
        return forkJoin(resto).pipe(map((outras) => [...primeira.itens, ...outras.flatMap((p) => p.itens)]));
      }),
    );
  }

  cargo(id: number): Observable<Cargo> {
    return this.http.get<Cargo>(`${this.base}/cargos/${id}`);
  }

  /** Cria o cargo (não publicado) e a revisão; `enviar` manda direto para aprovação. */
  criarCargo(dados: DadosCargo, enviar: boolean): Observable<{ id: number }> {
    return this.http.post<{ id: number }>(`${this.base}/cargos`, dados, { params: { enviar } });
  }

  /** Grava a revisão em andamento do cargo; a ficha publicada só muda quando o RH aprova. */
  salvarRevisaoCargo(id: number, dados: DadosCargo, enviar: boolean): Observable<void> {
    return this.http.put<void>(`${this.base}/cargos/${id}/revisao`, dados, { params: { enviar } });
  }

  excluirCargo(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/cargos/${id}`);
  }

  // ---- Revisões ----
  revisoes(): Observable<ItemRevisao[]> {
    return this.http.get<ItemRevisao[]>(`${this.base}/revisoes`);
  }

  revisao(id: number): Observable<DetalheRevisao> {
    return this.http.get<DetalheRevisao>(`${this.base}/revisoes/${id}`);
  }

  aprovarRevisao(id: number): Observable<void> {
    return this.http.post<void>(`${this.base}/revisoes/${id}/aprovar`, null);
  }

  reprovarRevisao(id: number, motivo: string): Observable<void> {
    return this.http.post<void>(`${this.base}/revisoes/${id}/reprovar`, { motivo });
  }

  // ---- Trilhas ----
  trilhas(busca: string | null): Observable<ItemTrilha[]> {
    const params = busca?.trim() ? new HttpParams().set('busca', busca.trim()) : undefined;
    return this.http.get<ItemTrilha[]>(`${this.base}/trilhas`, { params });
  }

  trilha(id: number): Observable<DetalheTrilha> {
    return this.http.get<DetalheTrilha>(`${this.base}/trilhas/${id}`);
  }

  criarTrilha(entrada: TrilhaEntrada): Observable<{ id: number; avisos: string[] }> {
    return this.http.post<{ id: number; avisos: string[] }>(`${this.base}/trilhas`, entrada);
  }

  atualizarTrilha(id: number, entrada: TrilhaEntrada): Observable<{ avisos: string[] }> {
    return this.http.put<{ avisos: string[] }>(`${this.base}/trilhas/${id}`, entrada);
  }

  excluirTrilha(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/trilhas/${id}`);
  }
}
