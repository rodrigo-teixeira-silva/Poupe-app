# 08: Integração do app com a API

> **Login:** desde a Etapa 17, o app exige login e cada usuário tem os próprios dados. O cliente envia o token em todas as chamadas e o renova sozinho. Veja [10-usuarios-e-login.md](10-usuarios-e-login.md).

O app (`poupe-app-Front-end`, Expo / React Native) usa a **API PoupeApp como fonte dos dados**. Antes, ele guardava tudo no aparelho (AsyncStorage). Agora os dados ficam no PostgreSQL e são os mesmos em qualquer aparelho.

## Como funciona

```
Tela ──dispatch(ação)──▶ store.tsx ──▶ reducer          (1) atualiza a tela na hora ("otimista")
                              │
                              └──▶ fila ──▶ sincronizar()  (2) envia a ação para a API, uma de cada vez, em ordem
                                              │
                                              └──▶ carregarEstado()  (3) recarrega o estado oficial do servidor
```

1. A tela chama `dispatch(...)` com as mesmas ações de antes (`saveItem`, `toggleStatus`, `setConfig`...). **As telas não mudaram.**
2. O `reducer` aplica a mudança na hora, para a tela responder sem esperar a rede.
3. A ação entra numa **fila** e é enviada para a API pela função `sincronizar`, sempre na ordem em que foi feita.
4. Depois de cada ação, o app **recarrega tudo da API**: ids novos, totais e as regras do servidor (por exemplo, a da renda base).
5. Se a API recusar (dados inválidos, categoria em uso...), o app mostra um alerta com a mensagem do servidor, e o recarregamento desfaz a mudança na tela.

### Arquivos do app

| Arquivo | Papel |
|---|---|
| `src/api/config.ts` | Endereço da API (`EXPO_PUBLIC_API_URL`) e tempo limite (10 s) |
| `src/api/client.ts` | `fetch` com tempo limite, JSON e conversão dos erros `ProblemDetails` em `ApiError` com a mensagem pronta para o usuário |
| `src/api/dtos.ts` | Tipos das respostas e requisições, espelhando os DTOs do backend |
| `src/api/poupeApi.ts` | Uma função por endpoint (`poupeApi.lancamentos.criar(...)`) |
| `src/api/sincronizacao.ts` | `carregarEstado` (API → telas) e `sincronizar` (ação da tela → API) |
| `src/store.tsx` | Estado global: carregamento, fila de sincronização, `erro` e `recarregar` |
| `App.tsx` | Tela "Sem conexão com a API" (com o endereço e o botão "Tentar novamente") e aviso no topo se a conexão cair depois |

### Ao abrir o app

`carregarEstado(2026)` faz **5 chamadas em paralelo**: configuração, categorias, meses do ano, **todos os lançamentos do ano** (`GET /api/lancamentos?ano=2026`, numa chamada só) e parcelamentos. Se algum dos 12 meses do ano ainda não existir na API, ele é criado (`POST /api/meses`), porque as telas sempre mostram os 12 meses.

### Ação da tela → endpoint

| Ação da tela | Chamada à API |
|---|---|
| `saveItem` (novo lançamento) | `POST /api/lancamentos` |
| `saveItem` (editar) | `PUT /api/lancamentos/{id}` |
| `toggleStatus` | `PATCH /api/lancamentos/{id}/status` |
| `deleteItem` | `DELETE /api/lancamentos/{id}` |
| `setMonth` (renda base/extra, valores à parte) | `PUT /api/meses/{id}` |
| `saveParcela` / `deleteParcela` | `POST`/`PUT`/`DELETE /api/parcelamentos` |
| `setConfig` (renda base, alerta) | `PUT /api/configuracao` |
| `setConfig` (categorias) | `POST /api/categorias` para as novas e `DELETE /api/categorias/{id}` para as removidas (409 se tiver lançamentos) |
| `gerarLancamentos` (botão "Gerar lançamentos nos meses" no parcelamento) | `POST /api/parcelamentos/{id}/lancamentos`; mostra quantos foram criados |
| `reset` ("Recarregar dados do servidor", nos Ajustes) | Nenhuma: só recarrega da API |

### Como os dados são convertidos

| No app | Na API |
|---|---|
| `Item.id` (texto) | `LancamentoDto.id` (número). Itens recém-criados têm id provisório `novo-...` até o recarregamento |
| `Item.cat` (nome) | `categoriaId`, pelo mapa nome → id que vem com as categorias |
| `Item.parcela` ("3/10", "1º") | `numeroParcela` (o número inicial) + `parcelamentoId`, encontrado **pelo nome**: igual, ou todas as palavras (2 ou mais) contidas ("Parcela TV papai" ~ "Parcela TV do papai"). É a mesma ideia do script de carga |
| Parcela sem parcelamento correspondente (ex.: Renner) | Só `numeroParcela`; volta como "2º" |
| `Parcela.inicio` ("2026-01") | `primeiraParcela` ("2026-01-01") |

## As duas regras decididas

### 1. Status: só "Pago" ou "Pendente"

O status vazio da planilha ("sem status") **passou a ser "Pendente"**, no app e na API: um lançamento não marcado como pago ainda não foi pago. O modal de lançamento do app já tratava o vazio como Pendente ao editar. O tipo `Status` do app ficou só com `'Pago' | 'Pendente'`, e o `seed.ts` teve os 19 status vazios convertidos.

Efeito: o total **pendente** dos meses que tinham itens sem status (março, junho, julho, agosto, setembro e dezembro) agora inclui esses itens, igual ao banco.

### 2. Renda base: cada mês guarda a sua

| Situação | O que acontece |
|---|---|
| Criar um mês | Ele copia a renda base da configuração |
| Mudar a renda base na configuração | O **mês atual e os próximos** que ainda usam o valor antigo passam a usar o novo |
| Meses que **já passaram** | Não mudam (histórico preservado) |
| Mês com renda **ajustada manualmente** (modal do mês) | Não muda: o valor é diferente do antigo, então foi uma escolha consciente |

A regra fica **no backend** (`ConfiguracaoService.AplicarNovaRendaBaseAsync`). O "hoje" vem de um `TimeProvider`, o que permite testar com uma data fixa (`ConfiguracaoServiceTests`). O app aplica a mesma regra na hora (`utils.aplicarNovaRendaBase`) e depois recarrega o valor oficial.

## Configurar e rodar

### 1. API

```bash
cd poupe-app-back
dotnet run --project src/PoupeApp.Web --launch-profile http   # navegador, simulador, emulador
dotnet run --project src/PoupeApp.Web --launch-profile lan    # celular físico na mesma rede Wi-Fi
```

O perfil **`lan`** escuta em `0.0.0.0:5211`, ou seja, aceita conexões de outros aparelhos da rede. No Windows, na primeira vez, **libere a porta 5211 no firewall** (o Windows pergunta; escolha "Redes privadas").

### 2. Endereço da API no app

Copie `.env.example` para `.env.local` (que o git ignora) e ajuste:

| Onde o app roda | `EXPO_PUBLIC_API_URL` |
|---|---|
| Navegador (Expo Web) ou simulador iOS | `http://localhost:5211` (padrão) |
| Emulador Android | `http://10.0.2.2:5211` |
| Celular físico (Expo Go) | `http://<IP-do-computador>:5211`. No Windows, veja o IP com `ipconfig` (IPv4 do Wi-Fi) |

Depois de mudar o `.env.local`, reinicie o Expo (`npx expo start -c`).

### 3. App

```bash
cd poupe-app-Front-end
npm ci
npx expo start
```

## CORS

CORS **só vale para o app rodando no navegador** (Expo Web). O app nativo (Expo Go, emulador, celular) não passa por CORS.

As origens permitidas ficam em `appsettings.Development.json`:

```json
"Cors": { "OrigensPermitidas": [ "http://localhost:8081", "http://localhost:19006" ] }
```

- `8081` é o servidor do Expo (Metro) e `19006` é o das versões antigas do Expo Web.
- Em produção, nenhuma origem vem configurada, e o CORS fica fechado até alguém incluir o domínio do site.
- Testado em `Web/CorsTests`: a origem permitida recebe `Access-Control-Allow-Origin`, e outra origem qualquer não recebe.

## Problemas comuns

| Sintoma | Causa e solução |
|---|---|
| Tela "Sem conexão com a API" | A API não está rodando, ou o endereço está errado. A tela mostra o endereço configurado |
| Funciona no navegador, mas não no celular | No celular, `localhost` é o próprio celular. Use o IP do computador e o perfil `lan`, e libere o firewall |
| Emulador Android não conecta em `localhost` | Use `10.0.2.2` |
| No navegador: erro de CORS no console | A origem do Expo Web não está em `Cors:OrigensPermitidas` |
| Alerta "Não foi possível salvar" | A API recusou a ação. A mensagem é a do servidor (ex.: "A categoria "Moradia" tem lançamentos e não pode ser excluída.") |

## Verificação feita

O código real do app (`src/api/*` e `utils.ts`, compilado para Node) rodou contra a API real e o PostgreSQL com os dados da planilha. Foram **19 verificações, todas aprovadas**:
- **Carga:** carregou 12 meses, 149 lançamentos, 6 parcelamentos e 10 categorias; novembro bate com a planilha (positivo 384,95, pendente 403,00); a TV de janeiro veio como "3/10".
- **Ações:** criou, alternou o status, editou e ligou um lançamento a um parcelamento pelo nome ("1/4"); alterou a renda do mês; criou e removeu categoria; remover uma categoria em uso foi recusado com a mensagem do servidor.
- **Regra da renda base:** com a renda em 7000, dezembro (o mês atual) mudou e novembro não.
- **Erro de conexão:** com a API fora do ar, a mensagem foi clara.
- **Final:** o banco voltou ao estado original.

Também passaram o `npm run typecheck` e o bundle Android (`expo export`). O app **não** foi aberto num celular ou emulador.
