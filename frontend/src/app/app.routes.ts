import { Routes } from '@angular/router';

const titulo = (t: string) => `${t} · Trilhas de carreira`;

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'indicadores' },
  {
    path: 'indicadores',
    title: titulo('Indicadores'),
    loadComponent: () => import('./paginas/indicadores').then((m) => m.IndicadoresPagina),
  },
  {
    path: 'indicadores/cargos-sem-trilha',
    title: titulo('Cargos sem trilha'),
    loadComponent: () => import('./paginas/cargos-sem-trilha').then((m) => m.CargosSemTrilhaPagina),
  },
  {
    path: 'acoes-necessarias',
    title: titulo('Ações necessárias'),
    loadComponent: () => import('./paginas/acoes-necessarias').then((m) => m.AcoesNecessariasPagina),
  },
  {
    path: 'cargos',
    title: titulo('Cadastre um cargo'),
    loadComponent: () => import('./paginas/cargos-lista').then((m) => m.CargosListaPagina),
  },
  {
    path: 'cargos/novo',
    title: titulo('Novo cargo'),
    loadComponent: () => import('./paginas/cargo-form').then((m) => m.CargoFormPagina),
  },
  {
    path: 'cargos/:id',
    title: titulo('Editar cargo'),
    loadComponent: () => import('./paginas/cargo-form').then((m) => m.CargoFormPagina),
  },
  {
    path: 'revisoes',
    title: titulo('Revisões'),
    loadComponent: () => import('./paginas/revisoes-lista').then((m) => m.RevisoesListaPagina),
  },
  {
    path: 'revisoes/:id',
    title: titulo('Revisão'),
    loadComponent: () => import('./paginas/revisao-detalhe').then((m) => m.RevisaoDetalhePagina),
  },
  {
    path: 'trilhas',
    title: titulo('Cadastre uma trilha'),
    loadComponent: () => import('./paginas/trilhas-lista').then((m) => m.TrilhasListaPagina),
  },
  {
    path: 'trilhas/nova',
    title: titulo('Nova trilha'),
    loadComponent: () => import('./paginas/trilha-form').then((m) => m.TrilhaFormPagina),
  },
  {
    path: 'trilhas/:id',
    title: titulo('Editar trilha'),
    loadComponent: () => import('./paginas/trilha-form').then((m) => m.TrilhaFormPagina),
  },
  { path: '**', redirectTo: 'indicadores' },
];
