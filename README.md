# Trilhas de carreira — módulo de Indicadores (perfil RH)

Somente a tela **Indicadores** e o código que a alimenta, para ser integrada a outro repositório (que tem o menu, o layout e as demais telas).

- **Back-end**: ASP.NET Core 8, só API (`GET /api/indicadores`), banco PostgreSQL (EF Core 8, somente leitura) ou em memória.
- **Front-end**: Angular 22, uma tela (`/indicadores`).

O painel mostra: trilhas cadastradas, cargos sem trilha, cargos cadastrados, resumo de ações necessárias (por tag), colaboradores por trilha e por cargo, top 10 cargos mais vistos e mais favoritados.

Os cards da tela continuam com links para `/trilhas`, `/cargos`, `/indicadores/cargos-sem-trilha` e `/acoes-necessarias`: essas rotas devem existir no repositório principal.

## Como rodar

Pré-requisitos: .NET SDK 8.0 e Node.js 22 ou mais novo.

1. API, com banco em memória (dados fictícios de colaboradores, favoritos e visualizações):
   ```bash
   dotnet run --project src/TrilhasCarreira.Web --launch-profile "Demonstracao (memoria)"
   ```
   Para usar PostgreSQL, rode os scripts de `database/` (001, 002 e 003, nessa ordem), ajuste `ConnectionStrings:Trilhas` e use o perfil `"Desenvolvimento (PostgreSQL)"`.
2. Front-end, em outro terminal:
   ```bash
   cd frontend
   npm install
   npm start
   ```
3. Abra `http://localhost:4200`. O `ng serve` repassa `/api` para `http://localhost:5080` (`frontend/proxy.conf.json`).

## Estrutura

```
src/
  TrilhasCarreira.Dominio/                 Entidades lidas pelos indicadores, regras das tags (RegrasAcoes) e interfaces
  TrilhasCarreira.Infraestrutura.Postgres/ EF Core + Npgsql: DbContext, repositórios e consultas dos indicadores
  TrilhasCarreira.Infraestrutura.Memoria/  Banco em memória para demonstração e testes
  TrilhasCarreira.Web/                     API (Api/Endpoints.cs), IndicadoresService e autenticação
database/                                  Scripts SQL de estrutura e carga inicial (banco compartilhado)
frontend/src/
  app/paginas/indicadores.ts               A tela de Indicadores
  app/api/                                 modelos.ts (tipos) e api.service.ts (GET /api/indicadores)
  app/compartilhado/                       cabeçalho da tela, lista de erros e formatação
  app/app.routes.ts                        exporta `rotasIndicadores` para o repositório principal
  styles.css                               estilos da tela (padrão Sally)
```

## Como integrar ao repositório principal

1. Copie `frontend/src/app/paginas/indicadores.ts`, `frontend/src/app/api/` e `frontend/src/app/compartilhado/` para o projeto Angular de lá.
2. Inclua `rotasIndicadores` (de `app.routes.ts`) nas rotas do repositório principal, ou crie a rota apontando para `IndicadoresPagina`.
3. Leve as regras de `styles.css` da seção "Painel de Indicadores" e as variáveis de `:root` (as de `body`, `a` e `.conteudo` já devem existir no layout de lá).
4. A API continua neste projeto .NET; o front-end chama `/api/indicadores` no mesmo domínio.

## Regras dos indicadores

- **Cargo sem trilha vinculada**: o cargo publicado não aparece em nenhuma trilha ativa. Cargos marcados como porta de entrada (Jovem Aprendiz, Estagiário) contam como presentes em toda trilha ativa.
- **Cadastro incompleto**: falta área, setor, CBO, competências ou algum campo de texto da ficha.
- **Desatualizado**: a última atualização aprovada tem mais de `RegrasAcoes:MesesParaDesatualizado` meses (padrão 12, RN05) ou não tem data.
- **Cargos mais vistos**: janela de `Indicadores:DiasCargosMaisVistos` dias (padrão 90).
- Cargos e trilhas excluídos logicamente (`ativo = false`) não entram nos indicadores.

## O que a TI precisa completar antes de produção

1. **SSO corporativo**: hoje só existe a autenticação de desenvolvimento. Em `Program.cs` está indicado como ligar o Entra ID; o papel do aplicativo deve se chamar `RhAdmin`.
2. **Integração com a folha**: preencher a tabela `colaboradores` (RNF06).
3. **Telas do colaborador**: gravam `inscricoes_trilha`, `favoritos` e `visualizacoes_cargo`, que alimentam os indicadores.

## Base de dados inicial

A carga inicial (`database/002_carga_inicial.sql` e o modo de demonstração) vem da **base final do RH, Planilha_Mor_1.xlsx**: 39 cargos com área, setor, CBO, salário-base, textos da ficha e competências. Como inclui salário-base, **o repositório deve ser privado**. A coluna "Remuneração Meta Batida" não é usada pela aplicação. A base final não tem a coluna de família de cargos; o campo ficou opcional.

## Pontos para validar com o RH

- A ordem dos cargos nas 6 trilhas da carga inicial é uma proposta.
- Cargos fora das trilhas (aparecem em "Cargos sem trilha"): Analista Tec de Sinistro I, Auxiliar Atendimento Cliente, Agente de Atendimento BPO, Analista de Atendimento, Vendedor Tecnico Pelicula e Operador de Estoque Engenharia.
- 12 cargos sem competências na base (#REF!): Assistente de Sinistro, Agente de Atendimento, Coordenador de Atendimento, Agente de Televendas, Consultor Comercial, Supervisor de Vendas, Gerente de Vendas, Gerente de Unidade, Operador de Estoque Engenharia, Estoquista, Ajudante de Motorista e Motorista.
- Sem salário-base válido: Operador de Estoque II (#N/A), Ajudante de Motorista e Motorista (0).
- Passos com salário-base menor que o cargo anterior (pela regra RN06, não aparecerão para o colaborador): Assistente de Sinistro → Analista de Sinistros I → Analista de Sinistros II; Auxiliar Adm Unidade → Assistente Adm Unidade; Vendedor Tecnico II → Lider de Unidade; Supervisor de Vendas → Gerente de Vendas.
- A área aparece escrita de formas diferentes ("Operacoes Assistencia" e "Operações Assistência").
- A coluna "Data de Ultima Atualização" está vazia: todos os cargos aparecem como "Desatualizado" até a primeira aprovação.
