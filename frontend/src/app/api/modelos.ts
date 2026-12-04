// Tipos da API de Indicadores (src/TrilhasCarreira.Web/Api/Endpoints.cs).
// A API serializa em camelCase.

export interface ContagemPorItem {
  id: number;
  nome: string;
  quantidade: number;
}

export interface ResumoAcoes {
  totalCargos: number;
  semTrilha: number;
  cadastroIncompleto: number;
  desatualizado: number;
}

export interface PainelIndicadores {
  trilhasCadastradas: number;
  colaboradoresEmTrilhas: number;
  cargosCadastrados: number;
  colaboradoresEmCargos: number;
  cargosSemTrilha: number;
  colaboradoresEmCargosSemTrilha: number;
  acoes: ResumoAcoes;
  colaboradoresPorTrilha: ContagemPorItem[];
  colaboradoresPorCargo: ContagemPorItem[];
  cargosMaisVistos: ContagemPorItem[];
  cargosMaisFavoritados: ContagemPorItem[];
  diasCargosMaisVistos: number;
}
