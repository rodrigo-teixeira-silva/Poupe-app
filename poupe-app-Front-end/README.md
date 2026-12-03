# Poup (React Native / Expo / TypeScript)

App criado a partir da planilha `Compromisso_melhorado.xlsx`.

## Como rodar

1. Instale o Node.js (versão LTS).
2. No terminal, dentro desta pasta:

   npm ci
   cp .env.example .env.local     # endereço da API: veja a tabela abaixo
   npx expo start

3. Abra o app **Expo Go** no celular e leia o QR code (ou pressione `a` para Android / `i` para iOS no emulador).

`npx expo install --fix` ajusta as versões das bibliotecas para a versão do Expo Go que você tem instalada.

## TypeScript

- Todo o código do app está em TypeScript (`.ts` / `.tsx`) com `strict` ligado; os tipos do domínio estão em `src/types.ts`.
- Os arquivos de configuração (`babel.config.js`) continuam em JavaScript, que é o padrão do Expo.
- Para checar os tipos: `npm run typecheck`.

## Telas

- **Início**: cabeçalho azul-marinho com o nome Poup, positivo do mês, medidor de gasto, atalhos, aviso de pendências e últimos lançamentos.
- **Resumo**: positivo do ano, os 12 meses com barra de % da renda gasta (vermelho acima do alerta) e destaques.
- **Mês**: positivo, renda, gastos, pendente e valores à parte; gastos por categoria; lançamentos (toque no status para alternar Pago/Pendente; toque na linha para editar; botão "Novo gasto").
- **Parcelas**: progresso de cada parcelamento, saldo restante e última parcela.
- **Ajustes**: renda base, limite de alerta, categorias e recarregar os dados do servidor.

## Observações

- **Login:** cada pessoa cria a própria conta (tela de entrar/criar conta) e só vê os próprios dados. O token fica guardado com o `expo-secure-store` (no navegador, no `localStorage`) e é renovado sozinho; em Ajustes há o botão **Sair**.
- Os dados vêm da **API PoupeApp** (`poupe-app-back`), que precisa estar rodando. O cliente HTTP fica em `src/api/`.
- Endereço da API em `EXPO_PUBLIC_API_URL` (arquivo `.env.local`):
  - navegador ou simulador iOS: `http://localhost:5211`;
  - emulador Android: `http://10.0.2.2:5211`;
  - celular físico: `http://<IP-do-computador>:5211`, com a API no perfil `lan`.
- Sem conexão, o app mostra a tela "Sem conexão com a API", com o endereço configurado e o botão "Tentar novamente".
- `src/data/seed.ts` guarda os dados originais da planilha. Ele é usado pelo script que popula o banco (`poupe-app-back/scripts/seed`), não pelo app.
- Detalhes: `index-memory-workspace/08-integracao-app-api.md`.
- Todas as fórmulas da planilha estão em `src/utils.ts`.
- Em Setembro e Outubro a planilha tinha duas colunas de valor; o app usa a primeira e mostra a segunda como "Valor alt." na linha.
