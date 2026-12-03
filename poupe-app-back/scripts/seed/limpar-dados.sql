-- =====================================================================
-- limpar-dados.sql: volta o banco ao estado logo depois das migrations
-- Apaga lançamentos, meses e parcelamentos; remove as categorias criadas
-- depois (mantém as 10 do seed da migration) e restaura a configuração padrão.
-- ⚠️ Use só em desenvolvimento.
-- =====================================================================

SET client_encoding = 'UTF8';

BEGIN;

TRUNCATE "Lancamentos", "MesesReferencia", "Parcelamentos" RESTART IDENTITY;

-- Categorias 1 a 10 vêm da migration; as demais foram criadas depois
DELETE FROM "Categorias" WHERE "CategoriaId" > 10;
SELECT setval(pg_get_serial_sequence('"Categorias"', 'CategoriaId'), 10);

UPDATE "Configuracoes"
   SET "RendaMensalBase" = 6000.00, "PercentualAlerta" = 0.9000
 WHERE "ConfiguracaoId" = 1;

COMMIT;

SELECT 'Categorias' AS tabela, count(*) AS registros FROM "Categorias"
UNION ALL SELECT 'Parcelamentos', count(*) FROM "Parcelamentos"
UNION ALL SELECT 'MesesReferencia', count(*) FROM "MesesReferencia"
UNION ALL SELECT 'Lancamentos', count(*) FROM "Lancamentos";
