import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { PainelIndicadores } from './modelos';

/** API do painel de Indicadores. Em desenvolvimento, /api passa pelo proxy (proxy.conf.json). */
@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);
  private readonly base = '/api';

  indicadores(): Observable<PainelIndicadores> {
    return this.http.get<PainelIndicadores>(`${this.base}/indicadores`);
  }
}
