import axios, { AxiosError, type InternalAxiosRequestConfig } from 'axios';
import { API_URL, TIMEOUT_MS } from './config';

// Erro de chamada à API, com a mensagem pronta para mostrar ao usuário.
// status 0 = não conseguiu falar com a API (desligada, endereço errado, sem rede, tempo esgotado)
export class ApiError extends Error {
  constructor(message: string, readonly status: number) {
    super(message);
    this.name = 'ApiError';
  }
}

// Formato das respostas de erro da API (ProblemDetails, RFC 9457)
interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}

// ---------- Sessão (token de acesso) ----------
export interface Sessao {
  email: string;
  accessToken: string;
  refreshToken: string;
}

let sessaoAtual: Sessao | null = null;
let aoMudarSessao: ((sessao: Sessao | null) => void) | null = null;
let renovacaoEmAndamento: Promise<boolean> | null = null;

export function definirSessao(sessao: Sessao | null): void {
  sessaoAtual = sessao;
}

export function aoAlterarSessao(callback: ((sessao: Sessao | null) => void) | null): void {
  aoMudarSessao = callback;
}

const ehRotaDeAutenticacao = (url?: string) => !!url && url.startsWith('/api/auth/');

// ---------- Instância do Axios ----------
const http = axios.create({
  baseURL: API_URL,
  timeout: TIMEOUT_MS,
  headers: { Accept: 'application/json' },
});

// Interceptor de requisição: injeta o token (exceto em rotas de auth)
http.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  if (sessaoAtual && !ehRotaDeAutenticacao(config.url)) {
    config.headers.Authorization = `Bearer ${sessaoAtual.accessToken}`;
  }
  return config;
});

// ---------- Renovação de token ----------
async function renovarSessao(): Promise<boolean> {
  const sessao = sessaoAtual;
  if (!sessao) return false;

  renovacaoEmAndamento ??= (async () => {
    try {
      const { data } = await http.post<{ accessToken: string; refreshToken: string }>(
        '/api/auth/refresh',
        { refreshToken: sessao.refreshToken },
      );
      sessaoAtual = { email: sessao.email, accessToken: data.accessToken, refreshToken: data.refreshToken };
      aoMudarSessao?.(sessaoAtual);
      return true;
    } catch {
      return false;
    } finally {
      renovacaoEmAndamento = null;
    }
  })();

  return renovacaoEmAndamento;
}

// Interceptor de resposta: em 401 tenta renovar e reenviar uma vez
http.interceptors.response.use(
  (r) => r,
  async (error: AxiosError) => {
    const original = error.config as InternalAxiosRequestConfig & { _tentouRenovar?: boolean };
    const status = error.response?.status ?? 0;

    // Não tenta renovar em rotas de auth, nem se já tentou, nem se não há sessão
    const deveRenovar =
      status === 401 &&
      original &&
      !original._tentouRenovar &&
      !ehRotaDeAutenticacao(original.url) &&
      !!sessaoAtual;

    if (deveRenovar) {
      original._tentouRenovar = true;
      if (await renovarSessao()) {
        return http(original); // Refaz a requisição original com o novo token
      }
      sessaoAtual = null;
      aoMudarSessao?.(null);
      return Promise.reject(new ApiError('Sua sessão expirou. Entre novamente.', 401));
    }

    // Converte outros erros para ApiError
    if (!error.response) {
      const msg = error.code === 'ECONNABORTED'
        ? `A API em ${API_URL} demorou demais para responder.`
        : `Não foi possível conectar à API em ${API_URL}. Verifique se ela está rodando e se o endereço está certo.`;
      return Promise.reject(new ApiError(msg, 0));
    }

    const { status: resStatus, data } = error.response;
    const problema = (data ?? {}) as ProblemDetails;
    const erros = problema.errors ? Object.values(problema.errors).flat().join(' ') : '';
    
    return Promise.reject(new ApiError(problema.detail || erros || problema.title || `Erro ${resStatus} na API.`, resStatus));
  },
);

// ---------- Wrappers (mantêm a assinatura antiga para o resto do app) ----------
async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
  const { data } = await http.request<T>({
    method: method as any,
    url: path,
    data: body,
  });
  return data;
}

export const api = {
  get: <T>(path: string) => request<T>('GET', path),
  post: <T>(path: string, body: unknown) => request<T>('POST', path, body),
  put: <T>(path: string, body: unknown) => request<T>('PUT', path, body),
  patch: <T>(path: string, body: unknown) => request<T>('PATCH', path, body),
  delete: (path: string) => request<void>('DELETE', path),
};

export const mensagemDeErro = (e: unknown): string => e instanceof Error ? e.message : 'Erro inesperado.';