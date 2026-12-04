// Endereço da API PoupeApp. Configure em .env.local (veja .env.example):
//   EXPO_PUBLIC_API_URL=http://192.168.0.10:5211
// - Navegador (Expo Web) e simulador iOS: http://localhost:5211
// - Emulador Android: http://10.0.2.2:5211
// - Celular físico (Expo Go): IP do computador na rede + API rodando com o perfil "lan"
const env = (globalThis as typeof globalThis & {
	process?: { env?: Record<string, string | undefined> };
}).process?.env;

export const API_URL = (env?.EXPO_PUBLIC_API_URL ?? 'http://localhost:5211').replace(/\/+$/, '');

// Tempo máximo de espera de cada requisição
export const TIMEOUT_MS = 10_000;
