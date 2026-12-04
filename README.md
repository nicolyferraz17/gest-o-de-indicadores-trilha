# Trilhas de carreira — telas do perfil RH

Aplicação ASP.NET Core 8 (Razor Pages + API REST) com banco PostgreSQL (EF Core 8).

| Tela | Rota | O que faz |
|---|---|---|
| Indicadores | `/Indicadores` | Trilhas e cargos cadastrados, cargos sem trilha, colaboradores por trilha e por cargo, ações necessárias, revisões pendentes, top 10 cargos mais vistos e mais favoritados |
| Cargos sem trilha | `/CargosSemTrilha` | Cargos que ainda não estão em nenhuma trilha |
| Ações necessárias | `/AcoesNecessarias` | Cargos com as tags **Cargo sem trilha vinculada**, **Cadastro incompleto** e **Desatualizado**, com filtro e paginação; "Revisar cargo" abre a tela de edição do cargo |
| Cadastre um cargo | `/CadastreUmCargo` | Lista com busca, cadastro, edição e exclusão de cargos |
| Cadastre uma trilha | `/CadastreUmaTrilha` | Lista de trilhas e editor com a sequência de cargos (etapas) |
| Revisões | `/Revisoes` | Aprovação ou reprovação das alterações nas fichas (RH Admin) |

As telas "Perfil" e "Possíveis trilhas" (do colaborador) aparecem no menu, mas ainda não fazem parte do projeto.

## Ver a aplicação pelo GitHub (Codespaces)

1. No repositório do GitHub, clique em **Code › Codespaces › Create codespace on main**.
2. Aguarde a preparação (alguns minutos na primeira vez). A aplicação sobe sozinha no modo de demonstração.
3. Quando aparecer o aviso da porta **5080**, clique em **Open in Browser**. Se não aparecer, abra a aba **Ports** e clique no ícone de globo da porta 5080.

Para mostrar a outra pessoa, mude a visibilidade da porta para "Private to Organization" ou "Public" na aba Ports. O codespace usa a cota de horas da conta do GitHub; pare-o quando terminar.

A cada envio para o GitHub, o build automático (aba **Actions**) compila o projeto, roda os scripts do banco num PostgreSQL e abre as telas com o banco real.

## Como rodar

Pré-requisito: .NET SDK 8.0.

### Demonstração, sem banco

```bash
dotnet run --project src/TrilhasCarreira.Web --launch-profile "Demonstracao (memoria)"
```

Usa o banco em memória com os 39 cargos da planilha do RH, as 6 trilhas propostas e **colaboradores, favoritos e visualizações fictícios** (só para os indicadores terem o que mostrar). Tudo se perde ao parar a aplicação. O acesso entra como um RH Admin de teste.

### Com PostgreSQL

1. Crie o banco e rode os scripts, nesta ordem:
   ```bash
   psql -d trilhas -f database/001_estrutura.sql
   psql -d trilhas -f database/002_carga_inicial.sql
   psql -d trilhas -f database/003_portas_de_entrada.sql
   ```
   Em um banco que já existe, rode só o `003`: ele cria a coluna `porta_de_entrada` e os cargos Jovem Aprendiz e Estagiário (pode rodar mais de uma vez).
2. Ajuste `ConnectionStrings:Trilhas` no `appsettings.json` (ou em variável de ambiente `ConnectionStrings__Trilhas`). Não deixe a senha no arquivo em produção.
3. Rode:
   ```bash
   dotnet run --project src/TrilhasCarreira.Web --launch-profile "Desenvolvimento (PostgreSQL)"
   ```

Os scripts foram testados no PostgreSQL 16. Se a TI preferir migrations do EF Core, gere a primeira com `dotnet ef migrations add Inicial` a partir do `TrilhasDbContext`; o mapeamento já segue os mesmos nomes dos scripts.

## Estrutura

```
src/
  TrilhasCarreira.Dominio/                 Entidades, regras (tags, trilha, salário) e interfaces. Sem dependências.
  TrilhasCarreira.Infraestrutura.Postgres/ EF Core + Npgsql: DbContext, repositórios e consultas dos indicadores
  TrilhasCarreira.Infraestrutura.Memoria/  Banco em memória para demonstração e testes
  TrilhasCarreira.Web/                     Telas (Pages/), serviços (Servicos/), API (Api/), autenticação
database/                                  Scripts SQL de estrutura e carga inicial
frontend/                                  Front-end Angular 22 que consome a API
```

## Regras de negócio implementadas

- **Cargo sem trilha vinculada**: o cargo está cadastrado, mas não aparece em nenhuma trilha ativa (pendência de construção de trilha). Vem das etapas cadastradas em "Cadastre uma trilha".
- **Cadastro incompleto**: falta área, setor, CBO, competências ou algum campo de texto da ficha. A dica da tag mostra o que falta.
- **Desatualizado**: a última atualização aprovada tem mais de `RegrasAcoes:MesesParaDesatualizado` meses (padrão 12, RN05) ou não tem data.
- **Fluxo de revisão (RN04)**: criar ou alterar um cargo gera uma revisão (rascunho → aguardando aprovação → aprovada ou reprovada). A ficha publicada só muda quando o RH Admin aprova, e a data da última atualização passa a ser o dia da aprovação. Só há uma revisão em andamento por cargo.
- **Competências**: cada cargo tem sua lista de competências (tabela `cargo_competencias`), editada no formulário do cargo, uma por linha. Elas fazem parte da ficha: entram na revisão, aparecem na comparação da aprovação e são excluídas junto com o cargo.
- **Exclusão lógica**: cargos e trilhas excluídos saem das telas e dos indicadores, mas ficam no banco. Um cargo que está numa trilha não pode ser excluído.
- **Porta de entrada**: cargos marcados como "porta de entrada em todas as trilhas" (Jovem Aprendiz e Estagiário) aparecem antes da etapa 1 em toda trilha ativa, sem precisar adicioná-los. Eles não podem entrar nas etapas, não contam como "cargo sem trilha" e entram no caminho mostrado na lista de trilhas. A marcação faz parte da ficha do cargo e passa pela revisão como os outros campos.
- **Regra salarial (RN06)**: ao salvar uma trilha, a tela avisa quando um passo leva a um cargo com salário-base menor (esse passo não aparecerá para o colaborador). O salário-base nunca aparece fora das telas do RH.

## API (todas as rotas exigem o perfil RH Admin)

| Método | Rota |
|---|---|
| GET | `/api/indicadores` e `/api/indicadores/cargos-sem-trilha` |
| GET | `/api/acoes-necessarias?tag=SemTrilha&pagina=1` e `/api/acoes-necessarias/resumo` |
| GET / POST | `/api/cargos` (busca e cadastro) |
| GET / DELETE | `/api/cargos/{id}` |
| PUT | `/api/cargos/{id}/revisao?enviar=true` |
| GET | `/api/revisoes` e `/api/revisoes/{id}` (com as diferenças para a aprovação) |
| POST | `/api/revisoes/{id}/aprovar` e `/api/revisoes/{id}/reprovar` |
| GET / POST | `/api/trilhas` |
| GET / PUT / DELETE | `/api/trilhas/{id}` |

## Front-end Angular (`frontend/`)

Front-end separado em **Angular 22** que usa só a API acima, com as mesmas telas e o mesmo visual das telas Razor: Indicadores, Cargos sem trilha, Ações necessárias, Cadastre um cargo (lista e ficha), Revisões (lista e aprovação) e Cadastre uma trilha (lista e montagem das etapas). Pré-requisito: Node.js 22 ou mais novo.

1. Suba a API (por exemplo, a demonstração em memória, que responde em `http://localhost:5080`).
2. Em outro terminal:
   ```bash
   cd frontend
   npm install
   npm start
   ```
3. Abra `http://localhost:4200`.

Em desenvolvimento, o `ng serve` repassa `/api` para `http://localhost:5080` (`frontend/proxy.conf.json`), então não é preciso liberar CORS. Em produção, publique o `frontend/dist/frontend/browser` (gerado por `npm run build`) no mesmo endereço da API, ou atrás do mesmo proxy, para que `/api` continue no mesmo domínio e o SSO valha para os dois.

```
frontend/src/app/
  api/            modelos.ts (tipos da API) e api.service.ts (um método por endpoint)
  compartilhado/  cabeçalho, lista de erros, mensagens de retorno e formatação (datas, R$, tags)
  paginas/        uma tela por arquivo; parâmetros de rota e de busca chegam como input()
```

## O que a TI precisa completar antes de produção

1. **SSO corporativo**: hoje só existe a autenticação de desenvolvimento, que só funciona no ambiente Development. Em `Program.cs` está indicado como ligar o Entra ID (Azure AD) com `Microsoft.Identity.Web`; o papel do aplicativo deve se chamar `RhAdmin`.
2. **Integração com a folha**: preencher a tabela `colaboradores` (nome, e-mail, cargo atual) por API ou carga diária (RNF06).
3. **Telas do colaborador**: são elas que vão gravar `inscricoes_trilha`, `favoritos` e `visualizacoes_cargo`, que alimentam os indicadores.
4. **Perfil Gestor**: quando existir, incluir a etapa de validação do gestor no fluxo de revisão.
5. **Auditoria (RNF08)**: a tabela `revisoes_cargo` já guarda quem propôs e quem decidiu cada alteração; falta registrar as alterações de trilhas.
6. **Testes automatizados** do domínio e dos serviços.
7. **Hospedagem**: o `Dockerfile` gera a imagem para Azure App Service ou servidor interno. Fora do ambiente Development a aplicação exige o SSO (item 1).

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
