import { api, type Sessao } from './client';

// Login e cadastro (ASP.NET Core Identity, em /api/auth)

interface TokenResposta {
  tokenType: string;
  accessToken: string;
  expiresIn: number;
  refreshToken: string;
}

export async function entrar(email: string, senha: string): Promise<Sessao> {
  const token = await api.post<TokenResposta>('/api/auth/login', { email: email.trim(), password: senha });
  return { email: email.trim(), accessToken: token.accessToken, refreshToken: token.refreshToken };
}

// Cria a conta e já entra com ela
export async function cadastrar(email: string, senha: string): Promise<Sessao> {
  await api.post<void>('/api/auth/register', { email: email.trim(), password: senha });
  return entrar(email, senha);
}
