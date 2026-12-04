import React, { createContext, useCallback, useContext, useEffect, useReducer, useRef, useState } from 'react';
import type { ReactNode } from 'react';
import { Alert } from 'react-native';
import { carregarEstado, sincronizar } from './services/sincronizacao';
import { aoAlterarSessao, definirSessao, mensagemDeErro, type Sessao } from './services/client';
import * as auth from './services/auth';
import { apagarSessao, lerSessao, salvarSessao } from './sessao/armazenamento';
import type { Action, AppState } from './types';
import { ANO, aplicarNovaRendaBase } from './utils';

// Estado global do app. A fonte dos dados é a API PoupeApp, e cada usuário tem os próprios dados:
// 0. sessão: ao abrir, recupera o login salvo; sem login, o app mostra a tela de entrar/criar conta;
// 1. com login, carrega tudo da API (carregarEstado);
// 2. cada ação atualiza a tela na hora (reducer, "otimista") e vai para a API numa fila, em ordem;
// 3. depois de cada ação, recarrega o estado oficial do servidor (ids novos, regras do backend).
// Se a API recusar a ação, mostra o motivo e o recarregamento desfaz a mudança na tela.

interface StoreValue {
  /** Usuário logado (null = tela de login). */
  sessao: Sessao | null;
  /** Lendo a sessão salva no aparelho (ao abrir o app). */
  iniciando: boolean;
  entrar: (email: string, senha: string) => Promise<void>;
  cadastrar: (email: string, senha: string) => Promise<void>;
  sair: () => Promise<void>;
  state: AppState;
  dispatch: (action: Action) => void;
  /** Dados carregados ao menos uma vez. */
  ready: boolean;
  /** Último erro de comunicação com a API (null = tudo certo). */
  erro: string | null;
  recarregar: () => Promise<void>;
}

const Ctx = createContext<StoreValue | null>(null);
const uid = (): string => 'novo-' + Date.now().toString(36) + Math.random().toString(36).slice(2, 6);

const VAZIO: AppState = { config: { rendaBase: 0, alerta: 0.9, categorias: [] }, months: {}, parcelas: [] };

function reducer(state: AppState, a: Action): AppState {
  switch (a.type) {
    case 'load':
      return a.state;
    case 'reset':
      return state; // "recarregar": tratado pela store, que busca tudo de novo na API
    case 'setConfig': {
      const novaRenda = a.patch.rendaBase;
      const mudouRenda = novaRenda !== undefined && novaRenda !== state.config.rendaBase;
      return {
        ...state,
        months: mudouRenda ? aplicarNovaRendaBase(state.months, state.config.rendaBase, novaRenda) : state.months,
        config: { ...state.config, ...a.patch },
      };
    }
    case 'setMonth':
      return { ...state, months: { ...state.months, [a.month]: { ...state.months[a.month], ...a.patch } } };
    case 'saveItem': {
      const m = state.months[a.month];
      const exists = m.items.some((i) => i.id === a.item.id);
      const items = exists
        ? m.items.map((i) => (i.id === a.item.id ? a.item : i))
        : [...m.items, { ...a.item, id: uid() }];
      return { ...state, months: { ...state.months, [a.month]: { ...m, items } } };
    }
    case 'deleteItem': {
      const m = state.months[a.month];
      return { ...state, months: { ...state.months, [a.month]: { ...m, items: m.items.filter((i) => i.id !== a.id) } } };
    }
    case 'toggleStatus': {
      const m = state.months[a.month];
      const items = m.items.map((i) =>
        i.id === a.id ? { ...i, status: i.status === 'Pago' ? ('Pendente' as const) : ('Pago' as const) } : i
      );
      return { ...state, months: { ...state.months, [a.month]: { ...m, items } } };
    }
    case 'saveParcela': {
      const exists = state.parcelas.some((p) => p.id === a.parcela.id);
      const parcelas = exists
        ? state.parcelas.map((p) => (p.id === a.parcela.id ? a.parcela : p))
        : [...state.parcelas, { ...a.parcela, id: uid() }];
      return { ...state, parcelas };
    }
    case 'deleteParcela':
      return { ...state, parcelas: state.parcelas.filter((p) => p.id !== a.id) };
    default:
      return state;
  }
}

export function StoreProvider({ children }: { children: ReactNode }) {
  const [state, localDispatch] = useReducer(reducer, VAZIO);
  const [ready, setReady] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [sessao, setSessao] = useState<Sessao | null>(null);
  const [iniciando, setIniciando] = useState(true);

  // Estado mais recente (para a fila de sincronização) e a própria fila
  const estadoAtual = useRef(state);
  estadoAtual.current = state;
  const fila = useRef<Promise<void>>(Promise.resolve());

  const recarregar = useCallback(async () => {
    try {
      localDispatch({ type: 'load', state: await carregarEstado(ANO) });
      setErro(null);
      setReady(true);
    } catch (e) {
      setErro(mensagemDeErro(e));
    }
  }, []);

  // Volta ao estado de "sem login": limpa os dados da tela
  const limpar = useCallback(() => {
    localDispatch({ type: 'load', state: VAZIO });
    setReady(false);
    setErro(null);
  }, []);

  // Ao abrir: recupera a sessão salva e carrega os dados do usuário
  useEffect(() => {
    // Token renovado pelo cliente: salva o novo. Sessão expirada: volta para o login.
    aoAlterarSessao((nova) => {
      setSessao(nova);
      if (nova) salvarSessao(nova);
      else {
        apagarSessao();
        limpar();
      }
    });
    (async () => {
      const salva = await lerSessao().catch(() => null);
      if (salva) {
        definirSessao(salva);
        setSessao(salva);
        await recarregar();
      }
      setIniciando(false);
    })();
    return () => aoAlterarSessao(null);
  }, [recarregar, limpar]);

  const iniciarSessao = useCallback(
    async (nova: Sessao) => {
      definirSessao(nova);
      await salvarSessao(nova);
      setSessao(nova);
      await recarregar();
    },
    [recarregar]
  );

  // Erros (senha errada, e-mail já cadastrado...) sobem para a tela de login mostrar
  const entrar = useCallback(async (email: string, senha: string) => iniciarSessao(await auth.entrar(email, senha)), [iniciarSessao]);
  const cadastrar = useCallback(async (email: string, senha: string) => iniciarSessao(await auth.cadastrar(email, senha)), [iniciarSessao]);

  const sair = useCallback(async () => {
    definirSessao(null);
    setSessao(null);
    await apagarSessao();
    limpar();
  }, [limpar]);

  const dispatch = useCallback(
    (acao: Action) => {
      if (acao.type === 'reset') {
        recarregar();
        return;
      }
      const antes = estadoAtual.current;
      localDispatch(acao); // tela atualizada na hora
      fila.current = fila.current.then(async () => {
        try {
          const mensagem = await sincronizar(acao, antes);
          if (mensagem) Alert.alert('Pronto', mensagem);
        } catch (e) {
          Alert.alert('Não foi possível salvar', mensagemDeErro(e));
        }
        await recarregar(); // estado oficial do servidor (ou desfaz a mudança, se a API recusou)
      });
    },
    [recarregar]
  );

  return (
    <Ctx.Provider value={{ sessao, iniciando, entrar, cadastrar, sair, state, dispatch, ready, erro, recarregar }}>
      {children}
    </Ctx.Provider>
  );
}

export function useStore(): StoreValue {
  const v = useContext(Ctx);
  if (!v) throw new Error('useStore deve ser usado dentro de <StoreProvider>');
  return v;
}
