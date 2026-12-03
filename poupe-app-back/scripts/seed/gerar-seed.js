#!/usr/bin/env node
// Gera popular-banco.sql a partir dos dados da planilha usados pelo app
// (poupe-app-Front-end/src/data/seed.ts).
//
// Uso (na raiz do repositório, com `npm ci` já rodado no front-end):
//   node poupe-app-back/scripts/seed/gerar-seed.js
//
// Rode de novo sempre que o seed.ts mudar e versione o .sql gerado.
// O SQL carrega os dados para UM usuário, informado na execução (psql -v email=...).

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
-- popular-banco.sql: carga de dados de DESENVOLVIMENTO do Poupe-app, para UM usuário
-- Gerado por scripts/seed/gerar-seed.js a partir de
-- poupe-app-Front-end/src/data/seed.ts (planilha Compromisso_melhorado.xlsx).
-- NÃO edite à mão: altere o seed.ts e rode o gerador de novo.
--
-- Uso (o usuário precisa existir: cadastre no app ou em POST /api/auth/register):
--   psql -v email=voce@exemplo.com -v ON_ERROR_STOP=1 -f popular-banco.sql
--
-- O que faz (tudo em uma transação; se algo falhar, nada é gravado):
--   1. APAGA os lançamentos, meses e parcelamentos DESSE usuário (os outros usuários não são afetados)
--   2. Grava a configuração do usuário (renda base e % de alerta)
--   3. Garante as categorias do usuário (não duplica as que já existem)
--   4. Insere ${SEED.parcelas.length} parcelamentos, ${meses.length} meses de ${ANO} e ${lancamentos.length} lançamentos
--
-- Pode ser rodado quantas vezes quiser: o resultado é sempre o mesmo.
-- ⚠️ Use só em desenvolvimento: o passo 1 apaga os dados existentes do usuário.
-- =====================================================================

SET client_encoding = 'UTF8';

BEGIN;

-- 0. Usuário dono dos dados (pelo e-mail informado em -v email=...)
CREATE TEMP TABLE _usuario ON COMMIT DROP AS
  SELECT "Id" AS id FROM "AspNetUsers" WHERE "NormalizedEmail" = upper(:'email');

DO $$
BEGIN
  IF (SELECT count(*) FROM _usuario) <> 1 THEN
    RAISE EXCEPTION 'Usuário não encontrado. Cadastre-o primeiro (no app ou em POST /api/auth/register).';
  END IF;
END $$;

-- 1. Limpa os dados de movimentação do usuário
DELETE FROM "Lancamentos"     WHERE "UsuarioId" = (SELECT id FROM _usuario);
DELETE FROM "MesesReferencia" WHERE "UsuarioId" = (SELECT id FROM _usuario);
DELETE FROM "Parcelamentos"   WHERE "UsuarioId" = (SELECT id FROM _usuario);

-- 2. Configuração do usuário (uma por usuário)
INSERT INTO "Configuracoes" ("UsuarioId", "RendaMensalBase", "PercentualAlerta")
SELECT id, ${num(SEED.config.rendaBase)}, ${Number(SEED.config.alerta).toFixed(4)} FROM _usuario
ON CONFLICT ("UsuarioId") DO UPDATE
   SET "RendaMensalBase" = EXCLUDED."RendaMensalBase", "PercentualAlerta" = EXCLUDED."PercentualAlerta";

-- 3. Categorias usadas pelo app
INSERT INTO "Categorias" ("UsuarioId", "Nome")
SELECT u.id, v.nome FROM _usuario u, (VALUES
${lista(SEED.config.categorias.map((c) => `  (${txt(c)})`))}
) AS v (nome)
ON CONFLICT ("UsuarioId", "Nome") DO NOTHING;

-- 4. Parcelamentos (aba "Parcelas")
INSERT INTO "Parcelamentos" ("UsuarioId", "Descricao", "ValorParcela", "NumeroParcelas", "PrimeiraParcela")
SELECT u.id, v.descricao, v.valor, v.parcelas, v.primeira FROM _usuario u, (VALUES
${lista(SEED.parcelas.map((p) => `  (${txt(p.nome)}, ${num(p.valor)}::numeric, ${int(p.total)}, DATE '${p.inicio}-01')`))}
) AS v (descricao, valor, parcelas, primeira);

-- 5. Meses de referência (uma aba mensal = um mês)
INSERT INTO "MesesReferencia" ("UsuarioId", "Ano", "Mes", "RendaBase", "RendaExtra", "ValoresAParte")
SELECT u.id, v.ano, v.mes, v.renda, v.extra, v.aparte FROM _usuario u, (VALUES
${lista(meses.map((m) => `  (${ANO}, ${m.n}, ${num(m.rendaBase ?? SEED.config.rendaBase)}::numeric, ${num(m.rendaExtra)}::numeric, ${num(m.valoresAParte)}::numeric)`))}
) AS v (ano, mes, renda, extra, aparte);

-- 6. Lançamentos: mês, categoria e parcelamento são ligados pelo NOME (do próprio usuário),
--    então o script não depende dos IDs gerados pelo banco.
--    ${lancamentos.length} lançamentos; ${comNumero} com número de parcela, dos quais ${vinculados} ligados a um parcelamento.
INSERT INTO "Lancamentos"
       ("UsuarioId", "Descricao", "Valor", "ValorAlternativo", "Status", "MesReferenciaId", "CategoriaId", "ParcelamentoId", "NumeroParcela")
SELECT u.id, v.descricao, v.valor, v.valor_alt, v.status, m."MesReferenciaId", c."CategoriaId", p."ParcelamentoId", v.numero_parcela
  FROM _usuario u
 CROSS JOIN (VALUES
${lista(lancamentos.map((l) => `    (${int(l.mes)}, ${int(l.ordem)}, ${txt(l.desc)}, ${num(l.valor)}::numeric, ${num(l.valorAlt)}::numeric, ${txt(status(l.status))}, ${txt(l.cat || 'Outros')}, ${txt(parcelamentoDo(l))}, ${int(numeroParcela(l.parcela))}::int)`))}
       ) AS v (mes, ordem, descricao, valor, valor_alt, status, categoria, parcelamento, numero_parcela)
  JOIN "MesesReferencia" m ON m."UsuarioId" = u.id AND m."Ano" = ${ANO} AND m."Mes" = v.mes
  JOIN "Categorias" c ON c."UsuarioId" = u.id AND c."Nome" = v.categoria
  LEFT JOIN "Parcelamentos" p ON p."UsuarioId" = u.id AND p."Descricao" = v.parcelamento
 ORDER BY v.mes, v.ordem;

-- Confere se nenhum lançamento ficou de fora (ex.: categoria inexistente)
DO $$
BEGIN
  IF (SELECT count(*) FROM "Lancamentos" WHERE "UsuarioId" = (SELECT id FROM _usuario)) <> ${lancamentos.length} THEN
    RAISE EXCEPTION 'Esperados ${lancamentos.length} lançamentos, mas a contagem não bate';
  END IF;
END $$;

-- Resumo da carga (antes do COMMIT, enquanto a tabela temporária existe)
SELECT 'Categorias' AS tabela, count(*) AS registros FROM "Categorias" WHERE "UsuarioId" = (SELECT id FROM _usuario)
UNION ALL SELECT 'Parcelamentos', count(*) FROM "Parcelamentos" WHERE "UsuarioId" = (SELECT id FROM _usuario)
UNION ALL SELECT 'MesesReferencia', count(*) FROM "MesesReferencia" WHERE "UsuarioId" = (SELECT id FROM _usuario)
UNION ALL SELECT 'Lancamentos', count(*) FROM "Lancamentos" WHERE "UsuarioId" = (SELECT id FROM _usuario);

COMMIT;
`;

fs.writeFileSync(saida, sql, 'utf8');
console.log(`Gerado ${path.relative(raiz, saida)}: ${SEED.parcelas.length} parcelamentos, ${meses.length} meses, ${lancamentos.length} lançamentos (${vinculados} ligados a parcelamentos).`);
