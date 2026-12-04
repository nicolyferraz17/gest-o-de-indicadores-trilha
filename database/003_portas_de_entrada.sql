-- Portas de entrada: cargos que aparecem antes da etapa 1 em todas as trilhas (Jovem Aprendiz, Estagiário).
-- Pode rodar mais de uma vez. Em banco novo, rode depois do 001 e do 002.
-- Os dois cargos entram publicados, mas sem ficha: o RH completa área, CBO, salário-base e o restante
-- pela tela de cadastro (eles aparecem em "Ações necessárias" como cadastro incompleto).
BEGIN;

ALTER TABLE cargos ADD COLUMN IF NOT EXISTS porta_de_entrada BOOLEAN NOT NULL DEFAULT FALSE;

INSERT INTO cargos (titulo, lideranca, porta_de_entrada, publicado, ativo, criado_em, atualizado_em)
SELECT v.titulo, FALSE, TRUE, TRUE, TRUE, now(), now()
FROM (VALUES ('Jovem Aprendiz'), ('Estagiário')) AS v (titulo)
WHERE NOT EXISTS (SELECT 1 FROM cargos c WHERE lower(c.titulo) = lower(v.titulo) AND c.ativo);

UPDATE cargos SET porta_de_entrada = TRUE
WHERE ativo AND lower(titulo) IN ('jovem aprendiz', 'estagiário');

COMMIT;
