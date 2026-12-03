import { api } from './client';
import type {
  AtualizarConfiguracaoRequest, AtualizarMesRequest, CategoriaDto, ConfiguracaoDto, LancamentoDto,
  GerarLancamentosResultado, MesReferenciaDto, ParcelamentoDto, SalvarLancamentoRequest, SalvarParcelamentoRequest, StatusLancamento,
} from './dtos';

// Uma função por endpoint da API (a tabela completa está no README do repositório)
export const poupeApi = {
  configuracao: {
    obter: () => api.get<ConfiguracaoDto>('/api/configuracao'),
    atualizar: (body: AtualizarConfiguracaoRequest) => api.put<ConfiguracaoDto>('/api/configuracao', body),
  },
  categorias: {
    listar: () => api.get<CategoriaDto[]>('/api/categorias'),
    criar: (nome: string) => api.post<CategoriaDto>('/api/categorias', { nome }),
    excluir: (id: number) => api.delete(`/api/categorias/${id}`),
  },
  meses: {
    listar: (ano: number) => api.get<MesReferenciaDto[]>(`/api/meses?ano=${ano}`),
    criar: (ano: number, mes: number) =>
      api.post<MesReferenciaDto>('/api/meses', { ano, mes, rendaExtra: 0, valoresAParte: 0 }),
    atualizar: (id: number, body: AtualizarMesRequest) => api.put<MesReferenciaDto>(`/api/meses/${id}`, body),
  },
  lancamentos: {
    listarDoAno: (ano: number) => api.get<LancamentoDto[]>(`/api/lancamentos?ano=${ano}`),
    criar: (body: SalvarLancamentoRequest) => api.post<LancamentoDto>('/api/lancamentos', body),
    atualizar: (id: number, body: SalvarLancamentoRequest) => api.put<LancamentoDto>(`/api/lancamentos/${id}`, body),
    alterarStatus: (id: number, status: StatusLancamento) =>
      api.patch<LancamentoDto>(`/api/lancamentos/${id}/status`, { status }),
    excluir: (id: number) => api.delete(`/api/lancamentos/${id}`),
  },
  parcelamentos: {
    listar: () => api.get<ParcelamentoDto[]>('/api/parcelamentos'),
    criar: (body: SalvarParcelamentoRequest) => api.post<ParcelamentoDto>('/api/parcelamentos', body),
    atualizar: (id: number, body: SalvarParcelamentoRequest) => api.put<ParcelamentoDto>(`/api/parcelamentos/${id}`, body),
    excluir: (id: number) => api.delete(`/api/parcelamentos/${id}`),
    // Sem categoria: a API usa a categoria "Parcelamentos"
    gerarLancamentos: (id: number) => api.post<GerarLancamentosResultado>(`/api/parcelamentos/${id}/lancamentos`, {}),
  },
};
