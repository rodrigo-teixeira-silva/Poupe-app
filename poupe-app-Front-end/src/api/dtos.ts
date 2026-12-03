// Contratos da API PoupeApp (espelham os DTOs do backend, em poupe-app-back/src/PoupeApp.Application)

export type StatusLancamento = 'Pago' | 'Pendente';

export interface CategoriaDto { id: number; nome: string }

export interface ConfiguracaoDto { rendaMensalBase: number; percentualAlerta: number }

export interface MesReferenciaDto {
  id: number;
  ano: number;
  mes: number;
  rendaBase: number;
  rendaExtra: number;
  valoresAParte: number;
  totalRenda: number;
  totalGastos: number;
  positivo: number;
  pendente: number;
  percentualGasto: number;
  quantidadeLancamentos: number;
}

export interface LancamentoDto {
  id: number;
  descricao: string;
  valor: number;
  valorAlternativo: number | null;
  status: StatusLancamento;
  mesReferenciaId: number;
  ano: number;
  mes: number;
  categoriaId: number;
  categoria: string | null;
  parcelamentoId: number | null;
  numeroParcela: number | null;
  parcela: string | null; // "3/10" quando ligado a um parcelamento
}

export interface ParcelamentoDto {
  id: number;
  descricao: string;
  valorParcela: number;
  numeroParcelas: number;
  primeiraParcela: string; // "2026-01-01"
  ultimaParcela: string;
  valorTotal: number;
  parcelasLancadas: number;
  parcelasRestantes: number;
  saldoRestante: number;
  quitado: boolean;
}

export interface SalvarLancamentoRequest {
  descricao: string;
  valor: number;
  valorAlternativo: number | null;
  status: StatusLancamento;
  mesReferenciaId: number;
  categoriaId: number;
  parcelamentoId: number | null;
  numeroParcela: number | null;
}

export interface SalvarParcelamentoRequest {
  descricao: string;
  valorParcela: number;
  numeroParcelas: number;
  primeiraParcela: string; // "2026-01-01"
}

export interface GerarLancamentosResultado { lancamentosCriados: number; parcelasQueJaExistiam: number; mesesCriados: number }

export interface AtualizarMesRequest { rendaBase: number; rendaExtra: number; valoresAParte: number }

export interface AtualizarConfiguracaoRequest { rendaMensalBase: number; percentualAlerta: number }
