-- =====================================================================
-- limpar-dados.sql: volta UM usuário ao estado de usuário novo
-- Apaga lançamentos, meses, parcelamentos e categorias do usuário e recria os dados
-- iniciais (configuração com renda 0 e alerta de 90% + as 10 categorias padrão).
-- Os outros usuários não são afetados.
--
-- Uso: psql -v email=voce@exemplo.com -v ON_ERROR_STOP=1 -f limpar-dados.sql
-- ⚠️ Use só em desenvolvimento.
-- =====================================================================

SET client_encoding = 'UTF8';

BEGIN;

CREATE TEMP TABLE _usuario ON COMMIT DROP AS
  SELECT "Id" AS id FROM "AspNetUsers" WHERE "NormalizedEmail" = upper(:'email');

DO $$
BEGIN
  IF (SELECT count(*) FROM _usuario) <> 1 THEN
    RAISE EXCEPTION 'Usuário não encontrado.';
  END IF;
END $$;

DELETE FROM "Lancamentos"     WHERE "UsuarioId" = (SELECT id FROM _usuario);
DELETE FROM "MesesReferencia" WHERE "UsuarioId" = (SELECT id FROM _usuario);
DELETE FROM "Parcelamentos"   WHERE "UsuarioId" = (SELECT id FROM _usuario);
DELETE FROM "Categorias"      WHERE "UsuarioId" = (SELECT id FROM _usuario);

-- Dados iniciais (os mesmos do DadosIniciaisService)
INSERT INTO "Configuracoes" ("UsuarioId", "RendaMensalBase", "PercentualAlerta")
SELECT id, 0, 0.9000 FROM _usuario
ON CONFLICT ("UsuarioId") DO UPDATE SET "RendaMensalBase" = 0, "PercentualAlerta" = 0.9000;

INSERT INTO "Categorias" ("UsuarioId", "Nome")
SELECT u.id, v.nome FROM _usuario u, (VALUES
  ('Moradia'), ('Contas'), ('Alimentação'), ('Saúde e bem-estar'), ('Educação'),
  ('Pessoal'), ('Compras'), ('Impostos'), ('Parcelamentos'), ('Outros')
) AS v (nome);

SELECT 'Categorias' AS tabela, count(*) AS registros FROM "Categorias" WHERE "UsuarioId" = (SELECT id FROM _usuario)
UNION ALL SELECT 'Parcelamentos', count(*) FROM "Parcelamentos" WHERE "UsuarioId" = (SELECT id FROM _usuario)
UNION ALL SELECT 'MesesReferencia', count(*) FROM "MesesReferencia" WHERE "UsuarioId" = (SELECT id FROM _usuario)
UNION ALL SELECT 'Lancamentos', count(*) FROM "Lancamentos" WHERE "UsuarioId" = (SELECT id FROM _usuario);

COMMIT;
