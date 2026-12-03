import type {
  CategoryRow,
  Config,
  Item,
  MonthData,
  MonthStats,
  Parcela,
  ParcelaStats,
} from "./types";

export const MESES = [
  "Janeiro",
  "Fevereiro",
  "Março",
  "Abril",
  "Maio",
  "Junho",
  "Julho",
  "Agosto",
  "Setembro",
  "Outubro",
  "Novembro",
  "Dezembro",
];
export const MESES_CURTO = [
  "Jan",
  "Fev",
  "Mar",
  "Abr",
  "Mai",
  "Jun",
  "Jul",
  "Ago",
  "Set",
  "Out",
  "Nov",
  "Dez",
];

// R$ 1.234,56 (sem depender de Intl, que varia entre aparelhos)
export function fmt(v: number | null | undefined): string {
  const n = Number(v) || 0;
  const neg = n < 0;
  const [int, dec] = Math.abs(n).toFixed(2).split(".");
  return `${neg ? "−" : ""}R$ ${int.replace(/\B(?=(\d{3})+(?!\d))/g, ".")},${dec}`;
}

export const pct = (v: number | null | undefined): string =>
  `${Math.round((v || 0) * 100)}%`;

// Aceita "1.234,56" (padrão BR) e também "12.50": o teclado decimal-pad de muitos
// aparelhos Android mostra ponto como separador decimal.
export function parseValor(s: string): number {
  let t = String(s).trim().replace(/R\$|\s/g, "");
  if (t.includes(",")) {
    // Vírgula presente: ela é o decimal e os pontos são milhar
    t = t.replace(/\./g, "").replace(",", ".");
  } else if ((t.match(/\./g) ?? []).length > 1 || /\.\d{3}$/.test(t)) {
    // "1.234.567" ou "1.234": pontos de milhar
    t = t.replace(/\./g, "");
  }
  // Caso restante ("12.5", "12.50", "1234"): ponto único é o decimal
  const n = parseFloat(t);
  return Number.isFinite(n) ? n : 0;
}

export function valorToInput(v?: number): string {
  return v ? String(v).replace(".", ",") : "";
}

/** Ano que o app controla (os meses 1–12 do estado são deste ano). */
export const ANO = 2026;

// Renda base efetiva do mês: a própria do mês, se gravada; senão a da configuração
export function rendaBaseDoMes(m: MonthData | undefined, config: Config): number {
  return m?.rendaBase ?? config.rendaBase;
}

// Meses de ANO que já terminaram na data informada (0 a 12)
export function mesesPassados(hoje: Date = new Date()): number {
  if (hoje.getFullYear() > ANO) return 12;
  if (hoje.getFullYear() < ANO) return 0;
  return hoje.getMonth(); // getMonth() é 0-based: em dezembro, 11 meses já passaram
}

// Regra da renda base (a mesma do backend, em ConfiguracaoService): cada mês guarda a sua.
// Ao mudar a renda da configuração:
// - meses que já passaram mantêm a renda que tinham (histórico);
// - o mês atual e os próximos que ainda usam o valor antigo passam a usar o novo;
// - meses com renda ajustada manualmente (valor diferente do antigo) não mudam.
// No app, isso é aplicado na hora (otimista); o servidor aplica a mesma regra e é a fonte oficial.
export function aplicarNovaRendaBase(
  months: Record<number, MonthData>,
  rendaAntiga: number,
  rendaNova: number,
  hoje: Date = new Date(),
): Record<number, MonthData> {
  const passados = mesesPassados(hoje);
  const result = { ...months };
  for (let n = 1; n <= 12; n++) {
    const m = result[n];
    if (!m) continue;
    if (n <= passados) {
      if (m.rendaBase === undefined) result[n] = { ...m, rendaBase: rendaAntiga };
    } else if (m.rendaBase === undefined || m.rendaBase === rendaAntiga) {
      result[n] = { ...m, rendaBase: rendaNova };
    }
  }
  return result;
}

// Equivalentes às fórmulas das abas mensais
export function monthStats(
  m: MonthData | undefined,
  config: Config,
): MonthStats {
  const items = m?.items ?? [];
  const renda = rendaBaseDoMes(m, config) + (m?.rendaExtra ?? 0);
  const gastos = items.reduce((s, i) => s + i.valor, 0);
  const pendente = items
    .filter((i) => i.status === "Pendente")
    .reduce((s, i) => s + i.valor, 0);
  return {
    renda,
    gastos,
    positivo: renda - gastos,
    pendente,
    valoresAParte: m?.valoresAParte ?? 0,
    pctGasto: renda ? gastos / renda : 0,
  };
}

// Equivalente ao bloco "Categoria / Total / % dos gastos"
export function categoryTotals(
  items: Item[],
  categorias: string[],
): CategoryRow[] {
  const total = items.reduce((s, i) => s + i.valor, 0);
  const map: Record<string, number> = {};
  categorias.forEach((c) => (map[c] = 0));
  let sem = 0;
  items.forEach((i) => {
    if (i.cat && i.cat in map) map[i.cat] += i.valor;
    else sem += i.valor;
  });
  const rows = categorias.map((c) => ({ cat: c, total: map[c] }));
  if (sem > 0) rows.push({ cat: "Sem categoria", total: sem });
  return rows
    .filter((r) => r.total > 0)
    .sort((a, b) => b.total - a.total)
    .map((r) => ({ ...r, share: total ? r.total / total : 0 }));
}

// Equivalente à aba "Parcelas"
export function parcelaStats(
  p: Parcela,
  today: Date = new Date(),
): ParcelaStats {
  const [y0, m0] = p.inicio.split("-").map(Number);
  const passados =
    (today.getFullYear() - y0) * 12 + (today.getMonth() + 1) - m0 + 1;
  const lancadas = Math.max(0, Math.min(p.total, passados));
  const restantes = p.total - lancadas;
  const fim = new Date(y0, m0 - 1 + p.total - 1, 1);
  return {
    lancadas,
    restantes,
    saldo: restantes * p.valor,
    totalValor: p.valor * p.total,
    ultima: `${MESES_CURTO[fim.getMonth()]}/${fim.getFullYear()}`,
    progresso: p.total ? lancadas / p.total : 0,
  };
}
