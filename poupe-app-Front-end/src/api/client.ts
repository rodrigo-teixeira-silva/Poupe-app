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
// O app guarda a sessão (store + armazenamento seguro); o cliente só a usa nas requisições.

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

// Avisada quando o token é renovado ou quando a sessão expira (para salvar/limpar e voltar ao login)
export function aoAlterarSessao(callback: ((sessao: Sessao | null) => void) | null): void {
  aoMudarSessao = callback;
}

const ehRotaDeAutenticacao = (path: string) => path.startsWith('/api/auth/');

// Token expirado: tenta renovar com o refreshToken (uma renovação por vez, compartilhada)
async function renovarSessao(): Promise<boolean> {
  const sessao = sessaoAtual;
  if (!sessao) return false;
  renovacaoEmAndamento ??= (async () => {
    try {
      const novo = await enviar<{ accessToken: string; refreshToken: string }>('POST', '/api/auth/refresh', { refreshToken: sessao.refreshToken });
      sessaoAtual = { email: sessao.email, accessToken: novo.accessToken, refreshToken: novo.refreshToken };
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

// Faz a requisição; se a API responder 401 (token expirado), renova o token e tenta de novo uma vez.
// Se não der para renovar, encerra a sessão (o app volta para a tela de login).
export async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
  try {
    return await enviar<T>(method, path, body);
  } catch (e) {
    if (!(e instanceof ApiError) || e.status !== 401 || ehRotaDeAutenticacao(path) || !sessaoAtual) throw e;
    if (await renovarSessao()) return enviar<T>(method, path, body);
    sessaoAtual = null;
    aoMudarSessao?.(null);
    throw new ApiError('Sua sessão expirou. Entre novamente.', 401);
  }
}

async function enviar<T>(method: string, path: string, body?: unknown): Promise<T> {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), TIMEOUT_MS);

  let response: Response;
  try {
    response = await fetch(`${API_URL}${path}`, {
      method,
      headers: {
        Accept: 'application/json',
        ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
        ...(sessaoAtual && !ehRotaDeAutenticacao(path) ? { Authorization: `Bearer ${sessaoAtual.accessToken}` } : {}),
      },
      body: body === undefined ? undefined : JSON.stringify(body),
      signal: controller.signal,
    });
  } catch {
    throw new ApiError(`Não foi possível conectar à API em ${API_URL}. Verifique se ela está rodando e se o endereço está certo.`, 0);
  } finally {
    clearTimeout(timer);
  }

  if (response.status === 204) return undefined as T;

  const texto = await response.text();
  let dados: unknown;
  try {
    dados = texto ? JSON.parse(texto) : undefined;
  } catch {
    dados = undefined;
  }

  if (!response.ok) {
    const problema = (dados ?? {}) as ProblemDetails;
    const erros = problema.errors ? Object.values(problema.errors).flat().join(' ') : '';
    throw new ApiError(problema.detail || erros || problema.title || `Erro ${response.status} na API.`, response.status);
  }

  return dados as T;
}

export const api = {
  get: <T>(path: string) => request<T>('GET', path),
  post: <T>(path: string, body: unknown) => request<T>('POST', path, body),
  put: <T>(path: string, body: unknown) => request<T>('PUT', path, body),
  patch: <T>(path: string, body: unknown) => request<T>('PATCH', path, body),
  delete: (path: string) => request<void>('DELETE', path),
};

export const mensagemDeErro = (e: unknown): string =>
  e instanceof Error ? e.message : 'Erro inesperado.';
