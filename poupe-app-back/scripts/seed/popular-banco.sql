-- =====================================================================
-- popular-banco.sql: carga de dados de DESENVOLVIMENTO do Poupe-app
-- Gerado por scripts/seed/gerar-seed.js a partir de
-- poupe-app-Front-end/src/data/seed.ts (planilha Compromisso_melhorado.xlsx).
-- NÃO edite à mão: altere o seed.ts e rode o gerador de novo.
--
-- O que faz (tudo em uma transação; se algo falhar, nada é gravado):
--   1. APAGA todos os lançamentos, meses e parcelamentos (reinicia os IDs)
--   2. Atualiza a configuração (renda base e % de alerta)
--   3. Garante as categorias (não duplica as que já existem)
--   4. Insere 6 parcelamentos, 12 meses de 2026 e 149 lançamentos
--
-- Pode ser rodado quantas vezes quiser: o resultado é sempre o mesmo.
-- ⚠️ Use só em desenvolvimento: os passos acima apagam os dados existentes.
--
-- Pré-requisito: migrations aplicadas (dotnet ef database update ...).
-- =====================================================================

SET client_encoding = 'UTF8';

BEGIN;

-- 1. Limpa os dados de movimentação (Categorias e Configuracoes são mantidas)
TRUNCATE "Lancamentos", "MesesReferencia", "Parcelamentos" RESTART IDENTITY;

-- 2. Configuração (registro único, Id 1, criado pela migration)
UPDATE "Configuracoes"
   SET "RendaMensalBase" = 6000.00,
       "PercentualAlerta" = 0.9000
 WHERE "ConfiguracaoId" = 1;

-- 3. Categorias usadas pelo app
INSERT INTO "Categorias" ("Nome") VALUES
  ('Moradia'),
  ('Contas'),
  ('Alimentação'),
  ('Saúde e bem-estar'),
  ('Educação'),
  ('Pessoal'),
  ('Compras'),
  ('Impostos'),
  ('Parcelamentos'),
  ('Outros')
ON CONFLICT ("Nome") DO NOTHING;

-- 4. Parcelamentos (aba "Parcelas")
INSERT INTO "Parcelamentos" ("Descricao", "ValorParcela", "NumeroParcelas", "PrimeiraParcela") VALUES
  ('TV', 400.00, 10, DATE '2025-11-01'),
  ('Viagem', 625.00, 8, DATE '2026-01-01'),
  ('Bifê + Ornamentação (Élore)', 2000.00, 2, DATE '2026-09-01'),
  ('Teclado', 358.01, 1, DATE '2026-09-01'),
  ('Nubank', 55.74, 11, DATE '2026-08-01'),
  ('Parcela TV do papai', 195.00, 5, DATE '2026-11-01');

-- 5. Meses de referência (uma aba mensal = um mês)
INSERT INTO "MesesReferencia" ("Ano", "Mes", "RendaBase", "RendaExtra", "ValoresAParte") VALUES
  (2026, 1, 6000.00, 0.00, 550.00),
  (2026, 2, 6000.00, 0.00, 400.00),
  (2026, 3, 6000.00, 1920.00, 550.00),
  (2026, 4, 6000.00, 0.00, 550.00),
  (2026, 5, 6000.00, 0.00, 550.00),
  (2026, 6, 6000.00, 0.00, 550.00),
  (2026, 7, 6000.00, 0.00, 550.00),
  (2026, 8, 6000.00, 0.00, 550.00),
  (2026, 9, 6000.00, 600.00, 0.00),
  (2026, 10, 6000.00, 0.00, 525.00),
  (2026, 11, 6000.00, 940.00, 427.00),
  (2026, 12, 6000.00, 940.00, 525.00);

-- 6. Lançamentos: mês, categoria e parcelamento são ligados pelo NOME,
--    então o script não depende dos IDs gerados pelo banco.
--    149 lançamentos; 43 com número de parcela, dos quais 25 ligados a um parcelamento.
INSERT INTO "Lancamentos"
       ("Descricao", "Valor", "ValorAlternativo", "Status", "MesReferenciaId", "CategoriaId", "ParcelamentoId", "NumeroParcela")
SELECT v.descricao, v.valor, v.valor_alt, v.status, m."MesReferenciaId", c."CategoriaId", p."ParcelamentoId", v.numero_parcela
  FROM (VALUES
    (1, 1, 'Água', 0.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (1, 2, 'Energia', 615.15::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (1, 3, 'Internet', 259.80::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (1, 4, 'Academia', 69.90::numeric, NULL::numeric, 'Pago', 'Saúde e bem-estar', NULL, NULL::int),
    (1, 5, 'Recarga cel.', 68.88::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (1, 6, 'Rancho', 691.00::numeric, NULL::numeric, 'Pago', 'Alimentação', NULL, NULL::int),
    (1, 7, 'IPTV', 35.00::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (1, 8, 'TV', 400.00::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'TV', 3::int),
    (1, 9, 'Aluguel', 600.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (1, 10, 'Oi fatura pendente', 67.20::numeric, NULL::numeric, 'Pendente', 'Contas', NULL, NULL::int),
    (1, 11, 'Preparatório CTFL', 297.00::numeric, NULL::numeric, 'Pago', 'Educação', NULL, NULL::int),
    (1, 12, 'Renner', 221.80::numeric, NULL::numeric, 'Pago', 'Parcelamentos', NULL, 1::int),
    (1, 13, 'Cabelo Lorena', 250.00::numeric, NULL::numeric, 'Pago', 'Pessoal', NULL, NULL::int),
    (1, 14, 'Viagem', 625.00::numeric, NULL::numeric, 'Pendente', 'Parcelamentos', 'Viagem', 1::int),
    (2, 1, 'Água', 100.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (2, 2, 'Energia', 565.35::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (2, 3, 'Internet', 259.80::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (2, 4, 'Academia', 69.90::numeric, NULL::numeric, 'Pago', 'Saúde e bem-estar', NULL, NULL::int),
    (2, 5, 'Recarga cel.', 65.99::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (2, 6, 'Rancho', 700.00::numeric, NULL::numeric, 'Pago', 'Alimentação', NULL, NULL::int),
    (2, 7, 'IPTV', 35.00::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (2, 8, 'TV', 400.00::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'TV', 4::int),
    (2, 9, 'Aluguel', 600.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (2, 10, 'Renner', 221.80::numeric, NULL::numeric, 'Pago', 'Parcelamentos', NULL, 2::int),
    (2, 11, 'Renner', 63.88::numeric, NULL::numeric, 'Pago', 'Parcelamentos', NULL, 1::int),
    (2, 12, 'Viagem', 625.00::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'Viagem', 2::int),
    (2, 13, 'Kimono', 350.00::numeric, NULL::numeric, 'Pago', 'Pessoal', NULL, NULL::int),
    (3, 1, 'Água', 100.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (3, 2, 'Energia', 527.34::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (3, 3, 'Internet', 259.80::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (3, 4, 'Academia', 69.90::numeric, NULL::numeric, 'Pago', 'Saúde e bem-estar', NULL, NULL::int),
    (3, 5, 'Recarga cel.', 65.99::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (3, 6, 'Rancho', 940.00::numeric, NULL::numeric, 'Pago', 'Alimentação', NULL, NULL::int),
    (3, 7, 'IPTV', 35.00::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (3, 8, 'TV', 400.00::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'TV', 5::int),
    (3, 9, 'Aluguel', 600.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (3, 10, 'Renner', 53.96::numeric, NULL::numeric, 'Pago', 'Parcelamentos', NULL, 3::int),
    (3, 11, 'Renner', 100.73::numeric, NULL::numeric, 'Pago', 'Parcelamentos', NULL, 2::int),
    (3, 12, 'Viagem', 625.00::numeric, NULL::numeric, 'Pendente', 'Parcelamentos', 'Viagem', 3::int),
    (4, 1, 'Água', 100.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (4, 2, 'Energia', 467.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (4, 3, 'Internet', 259.80::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (4, 4, 'Academia', 220.00::numeric, NULL::numeric, 'Pago', 'Saúde e bem-estar', NULL, NULL::int),
    (4, 5, 'Recarga cel.', 65.99::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (4, 6, 'Rancho', 900.00::numeric, NULL::numeric, 'Pago', 'Alimentação', NULL, NULL::int),
    (4, 7, 'IPTV', 35.00::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (4, 8, 'TV', 400.00::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'TV', 6::int),
    (4, 9, 'Aluguel', 600.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (4, 10, 'Renner', 221.80::numeric, NULL::numeric, 'Pago', 'Parcelamentos', NULL, 4::int),
    (4, 11, 'Renner', 53.95::numeric, NULL::numeric, 'Pago', 'Parcelamentos', NULL, 3::int),
    (4, 12, 'Viagem', 0.00::numeric, NULL::numeric, 'Pendente', 'Parcelamentos', 'Viagem', 4::int),
    (5, 1, 'Água', 35.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (5, 2, 'Energia', 0.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (5, 3, 'Internet', 259.80::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (5, 4, 'Academia', 69.90::numeric, NULL::numeric, 'Pago', 'Saúde e bem-estar', NULL, NULL::int),
    (5, 5, 'Recarga cel.', 65.99::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (5, 6, 'Rancho', 500.00::numeric, NULL::numeric, 'Pago', 'Alimentação', NULL, NULL::int),
    (5, 7, 'IPTV', 35.00::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (5, 8, 'TV', 400.00::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'TV', 7::int),
    (5, 9, 'Aluguel', 600.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (5, 10, 'Renner', 221.80::numeric, NULL::numeric, 'Pago', 'Parcelamentos', NULL, 5::int),
    (5, 11, 'Renner', 63.88::numeric, NULL::numeric, 'Pago', 'Parcelamentos', NULL, 4::int),
    (5, 12, 'Viagem', 625.00::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'Viagem', 5::int),
    (6, 1, 'Água', 35.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (6, 2, 'Energia', 0.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (6, 3, 'Internet', 259.80::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (6, 4, 'Academia', 69.90::numeric, NULL::numeric, 'Pago', 'Saúde e bem-estar', NULL, NULL::int),
    (6, 5, 'Recarga cel.', 65.99::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (6, 6, 'Rancho', 500.00::numeric, NULL::numeric, 'Pago', 'Alimentação', NULL, NULL::int),
    (6, 7, 'IPTV', 35.00::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (6, 8, 'TV', 400.00::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'TV', 8::int),
    (6, 9, 'Renner', 63.88::numeric, NULL::numeric, 'Pago', 'Parcelamentos', NULL, 5::int),
    (6, 10, 'Aluguel', 600.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (6, 11, 'Viagem', 625.00::numeric, NULL::numeric, 'Pendente', 'Parcelamentos', 'Viagem', 6::int),
    (7, 1, 'Água', 35.00::numeric, NULL::numeric, 'Pendente', 'Moradia', NULL, NULL::int),
    (7, 2, 'Energia', 0.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (7, 3, 'Internet', 259.80::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (7, 4, 'Academia', 69.90::numeric, NULL::numeric, 'Pago', 'Saúde e bem-estar', NULL, NULL::int),
    (7, 5, 'Recarga cel.', 65.99::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (7, 6, 'Rancho', 500.00::numeric, NULL::numeric, 'Pago', 'Alimentação', NULL, NULL::int),
    (7, 7, 'IPTV', 35.00::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (7, 8, 'TV', 400.00::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'TV', 9::int),
    (7, 9, 'Aluguel', 600.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (7, 10, 'Viagem', 625.00::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'Viagem', 7::int),
    (8, 1, 'Água', 100.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (8, 2, 'Energia', 0.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (8, 3, 'Internet', 259.80::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (8, 4, 'Academia', 69.90::numeric, NULL::numeric, 'Pago', 'Saúde e bem-estar', NULL, NULL::int),
    (8, 5, 'Recarga cel.', 65.99::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (8, 6, 'Rancho', 500.00::numeric, NULL::numeric, 'Pago', 'Alimentação', NULL, NULL::int),
    (8, 7, 'IPTV', 35.00::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (8, 8, 'TV', 400.00::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'TV', 10::int),
    (8, 9, 'Aluguel', 600.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (8, 10, 'Viagem', 625.00::numeric, NULL::numeric, 'Pendente', 'Parcelamentos', 'Viagem', 8::int),
    (9, 1, 'Água', 100.00::numeric, 100.00::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (9, 2, 'Energia', 845.47::numeric, 845.47::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (9, 3, 'Internet', 259.80::numeric, 259.80::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (9, 4, 'Academia', 137.50::numeric, 137.50::numeric, 'Pago', 'Saúde e bem-estar', NULL, NULL::int),
    (9, 5, 'Academia lorena', 100.00::numeric, 100.00::numeric, 'Pago', 'Saúde e bem-estar', NULL, NULL::int),
    (9, 6, 'Recarga cel.', 88.68::numeric, 99.99::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (9, 7, 'Rancho', 1200.00::numeric, 800.00::numeric, 'Pago', 'Alimentação', NULL, NULL::int),
    (9, 8, 'IPTV', 35.00::numeric, 25.00::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (9, 9, 'Aluguel', 600.00::numeric, 600.00::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (9, 10, 'Renner', 0.00::numeric, 182.56::numeric, 'Pago', 'Parcelamentos', NULL, 2::int),
    (9, 11, 'Renner', 87.54::numeric, 91.41::numeric, 'Pago', 'Parcelamentos', NULL, 6::int),
    (9, 12, 'Nubank', 55.74::numeric, 55.74::numeric, 'Pago', 'Parcelamentos', 'Nubank', 2::int),
    (9, 13, 'DAS MEI', 86.05::numeric, 0.00::numeric, 'Pago', 'Impostos', NULL, 8::int),
    (9, 14, 'Sinal', 112.19::numeric, 280.00::numeric, 'Pago', 'Outros', NULL, NULL::int),
    (9, 15, 'Bifê + Ornamentação', 2000.00::numeric, 0.00::numeric, 'Pendente', 'Parcelamentos', 'Bifê + Ornamentação (Élore)', 1::int),
    (9, 16, 'Teclado', 358.01::numeric, 358.01::numeric, 'Pendente', 'Parcelamentos', 'Teclado', 1::int),
    (10, 1, 'Energia', 754.63::numeric, 0.00::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (10, 2, 'Internet', 259.80::numeric, 259.80::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (10, 3, 'Academia', 137.50::numeric, 219.00::numeric, 'Pago', 'Saúde e bem-estar', NULL, NULL::int),
    (10, 4, 'Academia lorena', 100.00::numeric, 180.00::numeric, 'Pago', 'Saúde e bem-estar', NULL, NULL::int),
    (10, 5, 'Recarga cel.', 88.68::numeric, 71.94::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (10, 6, 'Rancho', 900.00::numeric, 1287.88::numeric, 'Pago', 'Alimentação', NULL, NULL::int),
    (10, 7, 'IPTV', 25.00::numeric, 25.00::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (10, 8, 'Aluguel', 600.00::numeric, 1050.00::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (10, 9, 'Renner', 0.00::numeric, 182.56::numeric, 'Pago', 'Parcelamentos', NULL, 3::int),
    (10, 10, 'Renner', 87.54::numeric, 87.54::numeric, 'Pago', 'Parcelamentos', NULL, 6::int),
    (10, 11, 'Nubank', 55.74::numeric, 55.74::numeric, 'Pago', 'Parcelamentos', 'Nubank', 3::int),
    (10, 12, 'Das Mei', 86.05::numeric, 0.00::numeric, 'Pago', 'Impostos', NULL, NULL::int),
    (10, 13, 'Bifê + Ornamentação', 2000.00::numeric, 2000.00::numeric, 'Pago', 'Parcelamentos', 'Bifê + Ornamentação (Élore)', 2::int),
    (11, 1, 'Internet', 259.80::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (11, 2, 'Academia', 219.00::numeric, NULL::numeric, 'Pendente', 'Saúde e bem-estar', NULL, NULL::int),
    (11, 3, 'Academia lorena', 184.00::numeric, NULL::numeric, 'Pendente', 'Saúde e bem-estar', NULL, NULL::int),
    (11, 4, 'Recarga cel.', 71.94::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (11, 5, 'Rancho', 800.00::numeric, NULL::numeric, 'Pago', 'Alimentação', NULL, NULL::int),
    (11, 6, 'IPTV', 25.00::numeric, NULL::numeric, 'Pago', 'Contas', NULL, NULL::int),
    (11, 7, 'Aluguel', 2100.00::numeric, NULL::numeric, 'Pago', 'Moradia', NULL, NULL::int),
    (11, 8, 'Renner', 182.56::numeric, NULL::numeric, 'Pago', 'Parcelamentos', NULL, 3::int),
    (11, 9, 'Renner', 87.54::numeric, NULL::numeric, 'Pago', 'Parcelamentos', NULL, NULL::int),
    (11, 10, 'Shopee', 374.47::numeric, NULL::numeric, 'Pago', 'Compras', NULL, NULL::int),
    (11, 11, 'Nubank', 55.74::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'Nubank', 4::int),
    (11, 12, 'Parcela TV papai', 195.00::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'Parcela TV do papai', 1::int),
    (11, 13, 'Das Mei', 0.00::numeric, NULL::numeric, 'Pendente', 'Impostos', NULL, NULL::int),
    (11, 14, 'Bifê + Ornamentação', 2000.00::numeric, NULL::numeric, 'Pago', 'Parcelamentos', 'Bifê + Ornamentação (Élore)', 2::int),
    (12, 1, 'Internet', 259.80::numeric, NULL::numeric, 'Pendente', 'Contas', NULL, NULL::int),
    (12, 2, 'Academia', 219.00::numeric, NULL::numeric, 'Pendente', 'Saúde e bem-estar', NULL, NULL::int),
    (12, 3, 'Academia lorena', 184.00::numeric, NULL::numeric, 'Pendente', 'Saúde e bem-estar', NULL, NULL::int),
    (12, 4, 'Recarga cel.', 71.94::numeric, NULL::numeric, 'Pendente', 'Contas', NULL, NULL::int),
    (12, 5, 'Rancho', 900.00::numeric, NULL::numeric, 'Pendente', 'Alimentação', NULL, NULL::int),
    (12, 6, 'IPTV', 25.00::numeric, NULL::numeric, 'Pendente', 'Contas', NULL, NULL::int),
    (12, 7, 'Aluguel', 2100.00::numeric, NULL::numeric, 'Pendente', 'Moradia', NULL, NULL::int),
    (12, 8, 'Renner', 0.00::numeric, NULL::numeric, 'Pendente', 'Parcelamentos', NULL, 5::int),
    (12, 9, 'Renner', 0.00::numeric, NULL::numeric, 'Pendente', 'Parcelamentos', NULL, 8::int),
    (12, 10, 'Nubank', 55.74::numeric, NULL::numeric, 'Pendente', 'Parcelamentos', 'Nubank', 5::int),
    (12, 11, 'Das Mei', 174.00::numeric, NULL::numeric, 'Pendente', 'Impostos', NULL, NULL::int),
    (12, 12, 'Shopee', 0.00::numeric, NULL::numeric, 'Pendente', 'Impostos', NULL, NULL::int)
       ) AS v (mes, ordem, descricao, valor, valor_alt, status, categoria, parcelamento, numero_parcela)
  JOIN "MesesReferencia" m ON m."Ano" = 2026 AND m."Mes" = v.mes
  JOIN "Categorias" c ON c."Nome" = v.categoria
  LEFT JOIN "Parcelamentos" p ON p."Descricao" = v.parcelamento
 ORDER BY v.mes, v.ordem;

-- Confere se nenhum lançamento ficou de fora (ex.: categoria inexistente)
DO $$
BEGIN
  IF (SELECT count(*) FROM "Lancamentos") <> 149 THEN
    RAISE EXCEPTION 'Esperados 149 lançamentos, mas % foram inseridos', (SELECT count(*) FROM "Lancamentos");
  END IF;
END $$;

COMMIT;

-- Resumo da carga
SELECT 'Categorias' AS tabela, count(*) AS registros FROM "Categorias"
UNION ALL SELECT 'Parcelamentos', count(*) FROM "Parcelamentos"
UNION ALL SELECT 'MesesReferencia', count(*) FROM "MesesReferencia"
UNION ALL SELECT 'Lancamentos', count(*) FROM "Lancamentos";
