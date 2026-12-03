#!/usr/bin/env node
// Gera popular-banco.sql a partir dos dados da planilha usados pelo app
// (poupe-app-Front-end/src/data/seed.ts).
//
// Uso (na raiz do repositório, com `npm ci` já rodado no front-end):
//   node poupe-app-back/scripts/seed/gerar-seed.js
//
// Rode de novo sempre que o seed.ts mudar e versione o .sql gerado.

const fs = require('fs');
const path = require('path');

const ANO = 2026;
const raiz = path.resolve(__dirname, '..', '..', '..');
const front = path.join(raiz, 'poupe-app-Front-end');
const saida = path.join(__dirname, 'popular-banco.sql');

// ---------- Lê o seed.ts com o TypeScript do próprio front-end ----------
let ts;
try {
  ts = require(path.join(front, 'node_modules', 'typescript'));
} catch {
  console.error('TypeScript não encontrado. Rode `npm ci` em poupe-app-Front-end primeiro.');
  process.exit(1);
}
const fonte = fs.readFileSync(path.join(front, 'src', 'data', 'seed.ts'), 'utf8');
const js = ts.transpileModule(fonte, { compilerOptions: { module: ts.ModuleKind.CommonJS } }).outputText;
const mod = { exports: {} };
new Function('module', 'exports', 'require', js)(mod, mod.exports, () => ({}));
const SEED = mod.exports.SEED;

// ---------- Regras de conversão (planilha/app -> banco) ----------

// Lançamentos cuja descrição não é igual ao nome do parcelamento na aba "Parcelas"
const APELIDOS_PARCELAMENTO = {
  'Bifê + Ornamentação': 'Bifê + Ornamentação (Élore)',
  'Parcela TV papai': 'Parcela TV do papai',
};

// "3/10" -> 3, "1º" -> 1, "8" -> 8, "Ultima" -> null
function numeroParcela(texto) {
  const m = String(texto || '').match(/^(\d+)/);
  return m ? Number(m[1]) : null;
}

// O banco só aceita Pago/Pendente; status vazio na planilha = ainda não pago
const status = (s) => (s === 'Pago' ? 'Pago' : 'Pendente');

const nomesParcelamentos = new Set(SEED.parcelas.map((p) => p.nome));
function parcelamentoDo(item) {
  if (!item.parcela) return null;
  const nome = APELIDOS_PARCELAMENTO[item.desc] ?? item.desc;
  return nomesParcelamentos.has(nome) ? nome : null;
}

// ---------- Helpers de SQL ----------
const txt = (s) => (s === null || s === undefined ? 'NULL' : `'${String(s).replace(/'/g, "''")}'`);
const num = (n) => (n === null || n === undefined ? 'NULL' : Number(n).toFixed(2));
const int = (n) => (n === null || n === undefined ? 'NULL' : String(Math.trunc(n)));
const lista = (linhas) => linhas.join(',\n');

// ---------- Monta o script ----------
const meses = Object.entries(SEED.months)
  .map(([n, m]) => ({ n: Number(n), ...m }))
  .sort((a, b) => a.n - b.n);

const lancamentos = meses.flatMap((m) =>
  m.items.map((i, idx) => ({ mes: m.n, ordem: idx + 1, ...i })),
);

const vinculados = lancamentos.filter((l) => parcelamentoDo(l)).length;
const comNumero = lancamentos.filter((l) => numeroParcela(l.parcela) !== null).length;

const sql = `-- =====================================================================
-- popular-banco.sql: carga de dados de DESENVOLVIMENTO do Poupe-app
-- Gerado por scripts/seed/gerar-seed.js a partir de
-- poupe-app-Front-end/src/data/seed.ts (planilha Compromisso_melhorado.xlsx).
-- NÃO edite à mão: altere o seed.ts e rode o gerador de novo.
--
-- O que faz (tudo em uma transação; se algo falhar, nada é gravado):
--   1. APAGA todos os lançamentos, meses e parcelamentos (reinicia os IDs)
--   2. Atualiza a configuração (renda base e % de alerta)
--   3. Garante as categorias (não duplica as que já existem)
--   4. Insere ${SEED.parcelas.length} parcelamentos, ${meses.length} meses de ${ANO} e ${lancamentos.length} lançamentos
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
   SET "RendaMensalBase" = ${num(SEED.config.rendaBase)},
       "PercentualAlerta" = ${Number(SEED.config.alerta).toFixed(4)}
 WHERE "ConfiguracaoId" = 1;

-- 3. Categorias usadas pelo app
INSERT INTO "Categorias" ("Nome") VALUES
${lista(SEED.config.categorias.map((c) => `  (${txt(c)})`))}
ON CONFLICT ("Nome") DO NOTHING;

-- 4. Parcelamentos (aba "Parcelas")
INSERT INTO "Parcelamentos" ("Descricao", "ValorParcela", "NumeroParcelas", "PrimeiraParcela") VALUES
${lista(SEED.parcelas.map((p) => `  (${txt(p.nome)}, ${num(p.valor)}, ${int(p.total)}, DATE '${p.inicio}-01')`))};

-- 5. Meses de referência (uma aba mensal = um mês)
INSERT INTO "MesesReferencia" ("Ano", "Mes", "RendaBase", "RendaExtra", "ValoresAParte") VALUES
${lista(meses.map((m) => `  (${ANO}, ${m.n}, ${num(m.rendaBase ?? SEED.config.rendaBase)}, ${num(m.rendaExtra)}, ${num(m.valoresAParte)})`))};

-- 6. Lançamentos: mês, categoria e parcelamento são ligados pelo NOME,
--    então o script não depende dos IDs gerados pelo banco.
--    ${lancamentos.length} lançamentos; ${comNumero} com número de parcela, dos quais ${vinculados} ligados a um parcelamento.
INSERT INTO "Lancamentos"
       ("Descricao", "Valor", "ValorAlternativo", "Status", "MesReferenciaId", "CategoriaId", "ParcelamentoId", "NumeroParcela")
SELECT v.descricao, v.valor, v.valor_alt, v.status, m."MesReferenciaId", c."CategoriaId", p."ParcelamentoId", v.numero_parcela
  FROM (VALUES
${lista(lancamentos.map((l) => `    (${int(l.mes)}, ${int(l.ordem)}, ${txt(l.desc)}, ${num(l.valor)}::numeric, ${num(l.valorAlt)}::numeric, ${txt(status(l.status))}, ${txt(l.cat || 'Outros')}, ${txt(parcelamentoDo(l))}, ${int(numeroParcela(l.parcela))}::int)`))}
       ) AS v (mes, ordem, descricao, valor, valor_alt, status, categoria, parcelamento, numero_parcela)
  JOIN "MesesReferencia" m ON m."Ano" = ${ANO} AND m."Mes" = v.mes
  JOIN "Categorias" c ON c."Nome" = v.categoria
  LEFT JOIN "Parcelamentos" p ON p."Descricao" = v.parcelamento
 ORDER BY v.mes, v.ordem;

-- Confere se nenhum lançamento ficou de fora (ex.: categoria inexistente)
DO $$
BEGIN
  IF (SELECT count(*) FROM "Lancamentos") <> ${lancamentos.length} THEN
    RAISE EXCEPTION 'Esperados ${lancamentos.length} lançamentos, mas % foram inseridos', (SELECT count(*) FROM "Lancamentos");
  END IF;
END $$;

COMMIT;

-- Resumo da carga
SELECT 'Categorias' AS tabela, count(*) AS registros FROM "Categorias"
UNION ALL SELECT 'Parcelamentos', count(*) FROM "Parcelamentos"
UNION ALL SELECT 'MesesReferencia', count(*) FROM "MesesReferencia"
UNION ALL SELECT 'Lancamentos', count(*) FROM "Lancamentos";
`;

fs.writeFileSync(saida, sql, 'utf8');
console.log(`Gerado ${path.relative(raiz, saida)}: ${SEED.parcelas.length} parcelamentos, ${meses.length} meses, ${lancamentos.length} lançamentos (${vinculados} ligados a parcelamentos).`);
