// Tipos da API REST do perfil RH (src/TrilhasCarreira.Web/Api/Endpoints.cs).
// A API serializa em camelCase e os enums como texto.

export type TagAcao = 'SemTrilha' | 'CadastroIncompleto' | 'Desatualizado';
export type StatusRevisao = 'Rascunho' | 'AguardandoAprovacao' | 'Aprovada' | 'Reprovada';
export type OrigemRevisao = 'NovoCargo' | 'Cadastro' | 'AcoesNecessarias';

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
  revisoesPendentes: number;
  colaboradoresPorTrilha: ContagemPorItem[];
  colaboradoresPorCargo: ContagemPorItem[];
  cargosMaisVistos: ContagemPorItem[];
  cargosMaisFavoritados: ContagemPorItem[];
  diasCargosMaisVistos: number;
}

export interface CargoSemTrilha {
  id: number;
  titulo: string;
  area: string | null;
  setor: string | null;
  colaboradores: number;
}

export interface ItemAcao {
  cargoId: number;
  cargo: string;
  area: string | null;
  /** DateOnly: "aaaa-mm-dd". */
  dataUltimaAtualizacao: string | null;
  tags: TagAcao[];
  camposFaltantes: string[];
  revisaoEmAndamento: StatusRevisao | null;
}

export interface PaginaAcoes {
  itens: ItemAcao[];
  pagina: number;
  totalPaginas: number;
  totalFiltrado: number;
  resumo: ResumoAcoes;
}

/** Conteúdo editável de uma ficha de cargo (corpo do POST/PUT de cargos). */
export interface DadosCargo {
  titulo: string;
  lideranca: boolean;
  /** Porta de entrada de todas as trilhas (ex.: Jovem Aprendiz, Estagiário). */
  portaDeEntrada: boolean;
  area: string | null;
  setor: string | null;
  familia: string | null;
  cbo: string | null;
  missaoDoCargo: string | null;
  descricaoSumaria: string | null;
  atividadesResponsabilidades: string | null;
  processosDaArea: string | null;
  requisitosTecnicos: string | null;
  indicadoresDeResultado: string | null;
  criteriosDeSucesso: string | null;
  salarioBase: number | null;
  competencias: string[];
}

export interface CompetenciaCargo {
  id: number;
  nome: string;
  ordem: number;
}

export interface Cargo extends Omit<DadosCargo, 'competencias'> {
  id: number;
  competencias: CompetenciaCargo[];
  dataUltimaAtualizacao: string | null;
  publicado: boolean;
  ativo: boolean;
  criadoEm: string;
  atualizadoEm: string;
}

export interface PaginaCargos {
  total: number;
  itens: Cargo[];
}

export interface ItemRevisao {
  id: number;
  cargoId: number;
  cargo: string | null;
  status: StatusRevisao;
  origem: OrigemRevisao;
  criadaPor: string;
  atualizadaEm: string;
}

export interface Diferenca {
  campo: string;
  atual: string | null;
  proposto: string | null;
}

export interface DetalheRevisao {
  id: number;
  cargoId: number;
  cargo: string | null;
  cargoPublicado: boolean;
  status: StatusRevisao;
  origem: OrigemRevisao;
  dados: DadosCargo;
  criadaPor: string;
  criadaEm: string;
  atualizadaEm: string;
  decididaPor: string | null;
  decididaEm: string | null;
  motivo: string | null;
  diferencas: Diferenca[];
}

export interface ItemTrilha {
  id: number;
  nome: string;
  area: string | null;
  quantidadeCargos: number;
  colaboradores: number;
  /** Cargos em ordem, separados por " → ". */
  caminho: string;
}

export interface EtapaTrilha {
  cargoId: number;
  ordem: number;
  cargo: string | null;
  salarioBase: number | null;
}

export interface DetalheTrilha {
  id: number;
  nome: string;
  area: string | null;
  descricao: string | null;
  atualizadoEm: string;
  etapas: EtapaTrilha[];
}

export interface TrilhaEntrada {
  nome: string;
  area: string | null;
  descricao: string | null;
  cargosEmOrdem: number[];
}
