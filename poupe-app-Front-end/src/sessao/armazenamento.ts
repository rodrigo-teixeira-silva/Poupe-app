import { Platform } from 'react-native';
import * as SecureStore from 'expo-secure-store';
import type { Sessao } from '../services/client';

// Guarda a sessão entre aberturas do app:
// - celular: armazenamento seguro do sistema (Keychain no iOS, Keystore no Android);
// - navegador (Expo Web): localStorage.
// Cada valor fica numa chave separada (o SecureStore tem limite de tamanho por valor).
const CHAVES = { email: 'poupe.email', accessToken: 'poupe.accessToken', refreshToken: 'poupe.refreshToken' } as const;
const naWeb = Platform.OS === 'web';

async function ler(chave: string): Promise<string | null> {
  return naWeb ? globalThis.localStorage?.getItem(chave) ?? null : SecureStore.getItemAsync(chave);
}

async function gravar(chave: string, valor: string): Promise<void> {
  if (naWeb) globalThis.localStorage?.setItem(chave, valor);
  else await SecureStore.setItemAsync(chave, valor);
}

async function apagar(chave: string): Promise<void> {
  if (naWeb) globalThis.localStorage?.removeItem(chave);
  else await SecureStore.deleteItemAsync(chave);
}

export async function lerSessao(): Promise<Sessao | null> {
  const [email, accessToken, refreshToken] = await Promise.all([ler(CHAVES.email), ler(CHAVES.accessToken), ler(CHAVES.refreshToken)]);
  return email && accessToken && refreshToken ? { email, accessToken, refreshToken } : null;
}

export async function salvarSessao(sessao: Sessao): Promise<void> {
  await Promise.all([gravar(CHAVES.email, sessao.email), gravar(CHAVES.accessToken, sessao.accessToken), gravar(CHAVES.refreshToken, sessao.refreshToken)]);
}

export async function apagarSessao(): Promise<void> {
  await Promise.all(Object.values(CHAVES).map(apagar));
}
