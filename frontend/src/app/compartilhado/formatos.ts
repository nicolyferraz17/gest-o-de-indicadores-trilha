import { HttpErrorResponse } from '@angular/common/http';
import { OrigemRevisao, StatusRevisao, TagAcao } from '../api/modelos';

/** Textos e classes CSS usados pelas telas (espelha Servicos/Visual.cs da API). */
export const fmt = {
  tag(tag: TagAcao): string {
    return { SemTrilha: 'Cargo sem trilha vinculada', CadastroIncompleto: 'Cadastro incompleto', Desatualizado: 'Desatualizado' }[tag];
  },

  classeTag(tag: TagAcao): string {
    return { SemTrilha: 'tag tag-info', CadastroIncompleto: 'tag tag-alerta', Desatualizado: 'tag tag-perigo' }[tag];
  },

  status(status: StatusRevisao): string {
    return { Rascunho: 'Rascunho', AguardandoAprovacao: 'Aguardando aprovação', Aprovada: 'Aprovada', Reprovada: 'Reprovada' }[status];
  },

  origem(origem: OrigemRevisao): string {
    return { NovoCargo: 'Cargo novo', Cadastro: 'Cadastre um cargo', AcoesNecessarias: 'Ações necessárias' }[origem];
  },

  /** DateOnly "aaaa-mm-dd" → "dd/mm/aaaa". */
  data(valor: string | null | undefined): string {
    if (!valor) return 'Sem data registrada';
    const [a, m, d] = valor.substring(0, 10).split('-');
    return `${d}/${m}/${a}`;
  },

  dataHora(valor: string | null | undefined): string {
    return valor ? new Date(valor).toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'short' }) : '';
  },

  moeda(valor: number | null | undefined): string {
    return valor == null ? 'Não informado' : valor.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
  },

  /** Largura da barra em %, proporcional ao maior valor. */
  largura(valor: number, maximo: number): string {
    return maximo <= 0 ? '0%' : `${Math.max(2, Math.round((valor * 100) / maximo))}%`;
  },
};

/** Converte a resposta de erro da API ({ erros: [...] }) em mensagens para a tela. */
export function errosDaApi(erro: unknown): string[] {
  if (erro instanceof HttpErrorResponse) {
    const lista = erro.error?.erros;
    if (Array.isArray(lista) && lista.length > 0) return lista;
    if (erro.status === 0) return ['Não foi possível falar com a API. Confira se ela está rodando em http://localhost:5080.'];
    if (erro.status === 404) return ['Registro não encontrado. Ele pode ter sido excluído.'];
    if (erro.status === 401 || erro.status === 403) return ['Você não tem o perfil RH Admin para esta ação.'];
    return [`A API respondeu com erro ${erro.status}.`];
  }
  return ['Erro inesperado. Tente de novo.'];
}
