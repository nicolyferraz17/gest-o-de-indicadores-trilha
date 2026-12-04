-- Trilhas de carreira — estrutura do banco (PostgreSQL 14+)
-- Nomes em snake_case, iguais aos que o EF Core usa (UseSnakeCaseNamingConvention).

BEGIN;

CREATE TABLE cargos (
    id                           SERIAL PRIMARY KEY,
    titulo                       VARCHAR(150) NOT NULL,
    lideranca                    BOOLEAN      NOT NULL DEFAULT FALSE,
    porta_de_entrada             BOOLEAN      NOT NULL DEFAULT FALSE, -- Jovem Aprendiz, Estagiário: entrada de todas as trilhas
    area                         VARCHAR(120),
    setor                        VARCHAR(120),
    familia                      VARCHAR(120),
    cbo                          VARCHAR(20),
    missao_do_cargo              TEXT,
    descricao_sumaria            TEXT,
    atividades_responsabilidades TEXT,
    processos_da_area            TEXT,
    requisitos_tecnicos          TEXT,
    indicadores_de_resultado     TEXT,
    criterios_de_sucesso         TEXT,
    salario_base                 NUMERIC(12,2),          -- restrito ao RH Admin (RN06)
    data_ultima_atualizacao      DATE,                   -- só muda quando o RH Admin aprova uma revisão
    publicado                    BOOLEAN      NOT NULL DEFAULT FALSE,
    ativo                        BOOLEAN      NOT NULL DEFAULT TRUE,   -- exclusão lógica
    criado_em                    TIMESTAMPTZ  NOT NULL DEFAULT now(),
    atualizado_em                TIMESTAMPTZ  NOT NULL DEFAULT now()
);
CREATE INDEX ix_cargos_titulo ON cargos (titulo);

-- Competências do cargo (sempre pertencem a um cargo; saem junto com ele).
CREATE TABLE cargo_competencias (
    id       SERIAL PRIMARY KEY,
    cargo_id INTEGER      NOT NULL REFERENCES cargos (id) ON DELETE CASCADE,
    nome     VARCHAR(150) NOT NULL,
    ordem    INTEGER      NOT NULL
);
CREATE INDEX ix_cargo_competencias_cargo_id ON cargo_competencias (cargo_id);

CREATE TABLE trilhas (
    id            SERIAL PRIMARY KEY,
    nome          VARCHAR(150) NOT NULL,
    area          VARCHAR(120),
    descricao     TEXT,
    ativo         BOOLEAN     NOT NULL DEFAULT TRUE,
    criado_em     TIMESTAMPTZ NOT NULL DEFAULT now(),
    atualizado_em TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE trilha_etapas (
    id        SERIAL PRIMARY KEY,
    trilha_id INTEGER NOT NULL REFERENCES trilhas (id) ON DELETE CASCADE,
    cargo_id  INTEGER NOT NULL REFERENCES cargos (id),
    ordem     INTEGER NOT NULL,
    CONSTRAINT ux_trilha_etapas_ordem UNIQUE (trilha_id, ordem),
    CONSTRAINT ux_trilha_etapas_cargo UNIQUE (trilha_id, cargo_id)
);
CREATE INDEX ix_trilha_etapas_cargo_id ON trilha_etapas (cargo_id);

-- Preenchida pela integração com a folha (RNF06). Só o mínimo necessário (LGPD).
CREATE TABLE colaboradores (
    id             SERIAL PRIMARY KEY,
    nome           VARCHAR(150) NOT NULL,
    email          VARCHAR(200) NOT NULL UNIQUE,
    cargo_atual_id INTEGER REFERENCES cargos (id),
    ativo          BOOLEAN NOT NULL DEFAULT TRUE
);
CREATE INDEX ix_colaboradores_cargo_atual_id ON colaboradores (cargo_atual_id);

CREATE TABLE inscricoes_trilha (
    id              SERIAL PRIMARY KEY,
    colaborador_id  INTEGER     NOT NULL REFERENCES colaboradores (id),
    trilha_id       INTEGER     NOT NULL REFERENCES trilhas (id),
    criada_em       TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT ux_inscricoes_trilha UNIQUE (colaborador_id, trilha_id)
);

CREATE TABLE favoritos (
    id             SERIAL PRIMARY KEY,
    colaborador_id INTEGER     NOT NULL REFERENCES colaboradores (id),
    cargo_id       INTEGER     NOT NULL REFERENCES cargos (id),
    criado_em      TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT ux_favoritos UNIQUE (colaborador_id, cargo_id)
);

CREATE TABLE visualizacoes_cargo (
    id             BIGSERIAL PRIMARY KEY,
    colaborador_id INTEGER REFERENCES colaboradores (id),
    cargo_id       INTEGER     NOT NULL REFERENCES cargos (id),
    data           TIMESTAMPTZ NOT NULL DEFAULT now()
);
CREATE INDEX ix_visualizacoes_cargo_data ON visualizacoes_cargo (data);

CREATE TABLE revisoes_cargo (
    id            SERIAL PRIMARY KEY,
    cargo_id      INTEGER     NOT NULL REFERENCES cargos (id),
    status        VARCHAR(30) NOT NULL,   -- Rascunho | AguardandoAprovacao | Aprovada | Reprovada
    origem        VARCHAR(30) NOT NULL,   -- NovoCargo | Cadastro | AcoesNecessarias
    dados         JSONB       NOT NULL,   -- conteúdo proposto da ficha
    criada_por    VARCHAR(200) NOT NULL,
    criada_em     TIMESTAMPTZ NOT NULL DEFAULT now(),
    atualizada_em TIMESTAMPTZ NOT NULL DEFAULT now(),
    decidida_por  VARCHAR(200),
    decidida_em   TIMESTAMPTZ,
    motivo        TEXT
);
-- Só uma revisão em andamento por cargo.
CREATE UNIQUE INDEX ux_revisoes_cargo_em_andamento
    ON revisoes_cargo (cargo_id) WHERE status IN ('Rascunho', 'AguardandoAprovacao');

COMMIT;
