// Ponte entre o estado do app (AppState, formato das telas) e a API PoupeApp:
// - carregarEstado: busca tudo na API e monta o AppState;
// - sincronizar: envia para a API a ação que a tela acabou de fazer.
import { ApiError } from './client';
import { poupeApi } from './poupeApi';
import type { LancamentoDto, MesReferenciaDto, ParcelamentoDto, SalvarLancamentoRequest, SalvarParcelamentoRequest } from './dtos';
import type { Action, AppState, Item, MonthData, Parcela } from '../types';

// ---------- API -> app ----------

export function lancamentoParaItem(l: LancamentoDto): Item {
  return {
    id: String(l.id),
    desc: l.descricao,
    cat: l.categoria ?? '',
    // "3/10" quando ligado a um parcelamento; senão só o número ("2º"), como na planilha
    parcela: l.parcela ?? (l.numeroParcela ? `${l.numeroParcela}º` : ''),
    valor: l.valor,
    status: l.status === 'Pago' ? 'Pago' : 'Pendente',
    valorAlt: l.valorAlternativo ?? undefined,
  };
}

export function parcelamentoParaParcela(p: ParcelamentoDto): Parcela {
  return {
    id: String(p.id),
    nome: p.descricao,
    valor: p.valorParcela,
    total: p.numeroParcelas,
    inicio: p.primeiraParcela.slice(0, 7), // "2026-01-01" -> "2026-01"
  };
}

// Busca configuração, categorias, meses, lançamentos e parcelamentos do ano e monta o estado do app.
// Meses do ano que ainda não existem na API são criados (o app sempre mostra os 12 meses).
export async function carregarEstado(ano: number): Promise<AppState> {
  let [configuracao, categorias, meses, lancamentos, parcelamentos] = await Promise.all([
    poupeApi.configuracao.obter(),
    poupeApi.categorias.listar(),
    poupeApi.meses.listar(ano),
    poupeApi.lancamentos.listarDoAno(ano),
    poupeApi.parcelamentos.listar(),
  ]);

  const faltando = [...Array(12)].map((_, i) => i + 1).filter((n) => !meses.some((m) => m.mes === n));
  if (faltando.length > 0) {
    for (const n of faltando) await poupeApi.meses.criar(ano, n);
    meses = await poupeApi.meses.listar(ano);
  }

  const months: Record<number, MonthData> = {};
  for (const m of meses as MesReferenciaDto[]) {
    months[m.mes] = {
      id: m.id,
      rendaBase: m.rendaBase,
      rendaExtra: m.rendaExtra,
      valoresAParte: m.valoresAParte,
      items: lancamentos.filter((l) => l.mes === m.mes).map(lancamentoParaItem),
    };
  }

  return {
    config: {
      rendaBase: configuracao.rendaMensalBase,
      alerta: configuracao.percentualAlerta,
      categorias: categorias.map((c) => c.nome),
    },
    months,
    parcelas: parcelamentos.map(parcelamentoParaParcela),
    categoriaIds: Object.fromEntries(categorias.map((c) => [c.nome, c.id])),
  };
}

// ---------- app -> API ----------

const ehIdDaApi = (id: string) => /^\d+$/.test(id);

const normalizar = (texto: string) =>
  texto.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase().split(/[^a-z0-9]+/).filter(Boolean);

// Liga o lançamento a um parcelamento pelo nome (mesma ideia do script de carga do banco):
// nome igual, ou todas as palavras (2 ou mais) de um contidas no outro ("Parcela TV papai" ~ "Parcela TV do papai")
function encontrarParcelamento(descricao: string, numero: number, parcelas: Parcela[]): Parcela | undefined {
  const desc = normalizar(descricao);
  const candidatas = parcelas.filter((p) => numero <= p.total);
  const igual = candidatas.find((p) => normalizar(p.nome).join(' ') === desc.join(' '));
  if (igual) return igual;
  return candidatas.find((p) => {
    const nome = normalizar(p.nome);
    const [menor, maior] = desc.length <= nome.length ? [desc, nome] : [nome, desc];
    return menor.length >= 2 && menor.every((palavra) => maior.includes(palavra));
  });
}

export function itemParaRequest(item: Item, mesReferenciaId: number, estado: AppState): SalvarLancamentoRequest {
  const ids = estado.categoriaIds ?? {};
  const categoriaId = ids[item.cat] ?? ids['Outros'];
  if (categoriaId === undefined) throw new ApiError(`A categoria "${item.cat}" não existe na API.`, 400);

  // "3/10", "3º" ou "3" -> 3
  const numero = Number(/^\s*(\d+)/.exec(item.parcela)?.[1]) || null;
  const parcelamento = numero ? encontrarParcelamento(item.desc, numero, estado.parcelas) : undefined;

  return {
    descricao: item.desc,
    valor: item.valor,
    valorAlternativo: item.valorAlt ?? null,
    status: item.status,
    mesReferenciaId,
    categoriaId,
    parcelamentoId: parcelamento ? Number(parcelamento.id) : null,
    numeroParcela: numero,
  };
}

export const parcelaParaRequest = (p: Parcela): SalvarParcelamentoRequest => ({
  descricao: p.nome,
  valorParcela: p.valor,
  numeroParcelas: p.total,
  primeiraParcela: `${p.inicio.slice(0, 7)}-01`,
});

function idDoMes(estado: AppState, mes: number): number {
  const id = estado.months[mes]?.id;
  if (id === undefined) throw new ApiError(`O mês ${mes} não existe na API. Recarregue os dados.`, 404);
  return id;
}

// Envia para a API a ação feita na tela. `antes` é o estado de antes da ação.
// Pode devolver uma mensagem para mostrar ao usuário (ex.: resultado de gerar lançamentos).
export async function sincronizar(acao: Action, antes: AppState): Promise<string | void> {
  switch (acao.type) {
    case 'setConfig': {
      const { patch } = acao;
      if (patch.rendaBase !== undefined || patch.alerta !== undefined) {
        await poupeApi.configuracao.atualizar({
          rendaMensalBase: patch.rendaBase ?? antes.config.rendaBase,
          percentualAlerta: patch.alerta ?? antes.config.alerta,
        });
      }
      if (patch.categorias) {
        const novas = patch.categorias.filter((c) => !antes.config.categorias.includes(c));
        const removidas = antes.config.categorias.filter((c) => !patch.categorias!.includes(c));
        for (const nome of novas) await poupeApi.categorias.criar(nome);
        for (const nome of removidas) {
          const id = antes.categoriaIds?.[nome];
          if (id !== undefined) await poupeApi.categorias.excluir(id); // 409 se tiver lançamentos
        }
      }
      return;
    }
    case 'setMonth': {
      const m = antes.months[acao.month];
      await poupeApi.meses.atualizar(idDoMes(antes, acao.month), {
        rendaBase: acao.patch.rendaBase ?? m.rendaBase ?? antes.config.rendaBase,
        rendaExtra: acao.patch.rendaExtra ?? m.rendaExtra,
        valoresAParte: acao.patch.valoresAParte ?? m.valoresAParte,
      });
      return;
    }
    case 'saveItem': {
      const body = itemParaRequest(acao.item, idDoMes(antes, acao.month), antes);
      const existe = ehIdDaApi(acao.item.id) && antes.months[acao.month].items.some((i) => i.id === acao.item.id);
      if (existe) await poupeApi.lancamentos.atualizar(Number(acao.item.id), body);
      else await poupeApi.lancamentos.criar(body);
      return;
    }
    case 'deleteItem':
      if (ehIdDaApi(acao.id)) await poupeApi.lancamentos.excluir(Number(acao.id));
      return;
    case 'toggleStatus': {
      const item = antes.months[acao.month]?.items.find((i) => i.id === acao.id);
      if (item && ehIdDaApi(item.id)) {
        await poupeApi.lancamentos.alterarStatus(Number(item.id), item.status === 'Pago' ? 'Pendente' : 'Pago');
      }
      return;
    }
    case 'saveParcela': {
      const body = parcelaParaRequest(acao.parcela);
      const existe = ehIdDaApi(acao.parcela.id) && antes.parcelas.some((p) => p.id === acao.parcela.id);
      if (existe) await poupeApi.parcelamentos.atualizar(Number(acao.parcela.id), body);
      else await poupeApi.parcelamentos.criar(body);
      return;
    }
    case 'deleteParcela':
      if (ehIdDaApi(acao.id)) await poupeApi.parcelamentos.excluir(Number(acao.id));
      return;
    case 'gerarLancamentos': {
      if (!ehIdDaApi(acao.id)) return;
      const r = await poupeApi.parcelamentos.gerarLancamentos(Number(acao.id));
      if (r.lancamentosCriados === 0) return 'Todas as parcelas já tinham lançamento.';
      const meses = r.mesesCriados > 0 ? ` (${r.mesesCriados} ${r.mesesCriados === 1 ? 'mês criado' : 'meses criados'})` : '';
      return `${r.lancamentosCriados} ${r.lancamentosCriados === 1 ? 'lançamento criado' : 'lançamentos criados'}${meses}.`;
    }
    case 'load':
    case 'reset':
      return; // não alteram dados na API
  }
}
