# 11: Checklist do projeto (pronto × falta)

Situação em **03/12/2026**, na branch `develop`. Cada item aponta o documento com os detalhes. Atualize este arquivo quando um item mudar de estado.

Legenda: ✅ pronto e verificado · ⚠️ pronto, com ressalva · ⬜ falta fazer

---

## Prioridade alta (o que fazer primeiro)

- [ ] **App fixo no ano de 2026.** A constante `ANO = 2026` (`src/utils.ts`) e os títulos "de 2026" (telas Início, Mês e Resumo) estão no código. Em **janeiro de 2027** o app continuará mostrando 2026. A API já aceita qualquer ano (`?ano=`); falta o app permitir trocar o ano (seletor nas telas Resumo e Mês) e usar o ano atual como padrão.
- [ ] **Abrir o PR `develop` → `main`**. O CI já passou no GitHub no push da `develop` ([execução 47198064313](https://github.com/rodrigo-teixeira-silva/Poupe-app/actions/runs/47198064313)).
- [ ] **Proteger a `main` no GitHub**, exigindo os dois checks do CI antes do merge. Precisa ser feito por quem administra o repositório ([09-ci.md](09-ci.md)).
- [ ] **Testar o app num celular ou emulador.** Até agora o código do app foi verificado por checagem de tipos, bundle Android e pela camada de API rodando contra a API real, mas as telas não foram abertas num aparelho.
- [ ] **Recriar os dados de desenvolvimento para você:** a migration `MultiUsuario` apagou os dados antigos. Crie sua conta e rode `popular-banco` com o seu e-mail. No banco de desenvolvimento ficaram dois usuários de teste, `ana@poupe.dev` (com a planilha) e `bruno@poupe.dev` (vazio), ambos com a senha `Senha123`. Apague-os se não for usar ([06-popular-banco.md](06-popular-banco.md)).

---

## Backend: arquitetura e código

- ✅ Clean Architecture em 4 camadas (Domain, Application, Infra, Web) na solução `PoupeApp.slnx` ([01-arquitetura.md](01-arquitetura.md))
- ✅ .NET 10 (LTS); versões de pacotes fixas e centralizadas em `Directory.Packages.props`; build sem avisos
- ✅ Tudo assíncrono, com `CancellationToken` do controller até o EF Core
- ✅ Um controller por recurso, com a base comum `ApiControllerBase` ([04-guia-de-continuidade.md](04-guia-de-continuidade.md))
- ✅ Repositório base genérico (`Repository<T>`) e validações reutilizáveis (`Validar`)
- ✅ Tratamento global de erros: `ProblemDetails` em português, erros do PostgreSQL traduzidos em 409/400, sem vazar detalhes em produção ([07-tratamento-de-erros.md](07-tratamento-de-erros.md))
- ✅ `[ProducesResponseType]` em todos os endpoints: o Swagger documenta o sucesso e cada erro
- ✅ `TimeProvider` nas regras que dependem do "hoje" (renda base e parcelas)
- ⬜ Health check (`/health`), para monitoramento e para o deploy
- ⬜ Logs estruturados com correlação (`traceId` nos logs), por exemplo com Serilog ou OpenTelemetry

## Backend: funcionalidades (API)

- ✅ **Categorias:** CRUD, nome único por usuário, não exclui categoria em uso (409)
- ✅ **Meses:** CRUD, totais (positivo, pendente, % gasto), renda base copiada da configuração
- ✅ **Lançamentos:** CRUD, status Pago/Pendente (`PATCH`), lista por mês, filtros (ano, categoria, status) e paginação (`X-Total-Count`)
- ✅ **Parcelamentos:** CRUD, parcelas lançadas/restantes/saldo/quitado, **geração automática dos lançamentos** de cada mês
- ✅ **Validações de parcela:** mesma parcela não pode ter dois lançamentos (409), e a parcela precisa estar no mês certo (400)
- ✅ **Configuração:** renda base e % de alerta. Mudar a renda atualiza o mês atual e os próximos; os meses passados ficam como estavam ([08-integracao-app-api.md](08-integracao-app-api.md))
- ⬜ Endpoint de **resumo do ano** (totais dos 12 meses, equivalente à tela Resumo do app)
- ⬜ **Alerta** quando o % gasto passar do percentual de alerta (o dado existe; falta expor ou avisar)
- ⬜ Editar e excluir em lote (ex.: marcar vários lançamentos como pagos)

## Banco de dados

- ✅ PostgreSQL 17, com migrations `CriacaoInicial` e `MultiUsuario` aplicadas e em sincronia com o modelo
- ✅ Regras no banco: CHECKs, índices únicos por usuário, chaves estrangeiras com cascata/SetNull/NoAction
- ✅ Dockerfile e docker-compose do PostgreSQL ([05-docker.md](05-docker.md))
- ✅ Scripts para popular e limpar os dados de **um usuário**, nas versões PowerShell e bash ([06-popular-banco.md](06-popular-banco.md))
- ⚠️ **Dado da planilha que as validações novas recusariam:** em novembro, "Bifê + Ornamentação 2/2" repete a parcela de outubro e está no mês errado. Ele continua no banco, mas a API recusa editá-lo até a parcela ser corrigida (no app ou no `seed.ts` + nova carga)
- ⬜ Backup automático do banco (hoje, só o comando manual com `pg_dump` em [05-docker.md](05-docker.md))

## Usuários e segurança

- ✅ **Multiusuário:** cadastro, login e token (ASP.NET Core Identity), e cada usuário só vê e altera os próprios dados ([10-usuarios-e-login.md](10-usuarios-e-login.md))
- ✅ Isolamento garantido no banco (filtro global + dono automático), testado entre dois usuários
- ✅ Dados iniciais por usuário, seguros com chamadas em paralelo
- ✅ Senha com regras mínimas e mensagens em português; o Identity bloqueia a conta depois de várias senhas erradas (*lockout*)
- ✅ CORS restrito às origens configuradas
- ⚠️ **Concorrência** (o mesmo registro editado ao mesmo tempo): não implementada, por decisão; com os dados por usuário o risco é mínimo. Como ativar está em [10-usuarios-e-login.md](10-usuarios-e-login.md)
- ⬜ **HTTPS obrigatório** fora de desenvolvimento
- ⬜ **Limite de tentativas** na rota de login (rate limiting)
- ⬜ **Envio de e-mail:** confirmação de conta e "esqueci a senha" (as rotas existem; falta configurar o envio)
- ⬜ **Chaves do Data Protection persistidas**: sem isso, reiniciar o servidor em produção pode invalidar as sessões
- ⬜ **Senha do banco fora do `appsettings.json`** (user secrets em desenvolvimento, variáveis de ambiente em produção)
- ⬜ Excluir a própria conta pelo app (LGPD)

## App (Expo / React Native)

- ✅ Telas: Início, Resumo, Mês, Parcelas e Ajustes
- ✅ Integração com a API: cliente HTTP tipado, fila de sincronização, recarga do estado oficial e alerta quando a API recusa ([08-integracao-app-api.md](08-integracao-app-api.md))
- ✅ Login e cadastro; token no `expo-secure-store` com renovação automática; botão Sair
- ✅ Tela "Sem conexão com a API" e aviso no topo quando a conexão cai
- ✅ Botão "Gerar lançamentos nos meses" no parcelamento
- ✅ `node_modules` fora do git; `.gitignore` do Expo; `.env.example` com o endereço da API por ambiente
- ✅ Bugs corrigidos: leitura de valores com ponto (`12.50`), chave `caju` no seed, status vazio → Pendente
- ⬜ **Seleção de ano** (ver Prioridade alta)
- ⬜ **Testado num aparelho** (ver Prioridade alta)
- ⬜ Usar o filtro e a paginação da API nas telas (hoje o app carrega o ano inteiro de uma vez)
- ⬜ Modo offline (hoje, sem API, o app mostra a tela de erro)
- ⬜ **Atualizar o Expo** (SDK 54 → 58) para eliminar as **9 vulnerabilidades** (3 altas) que restam nas ferramentas de build. É uma mudança grande; as telas precisam ser testadas depois
- ⬜ Build de produção (EAS Build) e publicação nas lojas

## Qualidade e testes

- ✅ **127 testes automatizados** no backend: Domain, Application, Infra (incluindo o SQL do PostgreSQL) e API em memória (CRUD, erros, autenticação, isolamento, CORS)
- ✅ Verificação ponta a ponta feita manualmente: o código do app contra a API real e o PostgreSQL, com dois usuários
- ✅ Corretor ortográfico (cSpell) configurado para inglês e português
- ⬜ Testes automatizados no **front-end** (hoje só a checagem de tipos)
- ⬜ Testes de integração com **PostgreSQL real** (Testcontainers); hoje os testes usam banco em memória, que não aplica índices únicos nem CHECKs
- ⬜ Medir a cobertura de código no CI

## CI/CD e operação

- ✅ GitHub Actions: build e testes do backend (avisos como erros) e checagem de tipos e versões do front em cada PR ([09-ci.md](09-ci.md))
- ✅ CI verificado no GitHub: os dois jobs passaram no primeiro push (commit `51648e3`)
- ⬜ Proteção da `main` (ver Prioridade alta)
- ⬜ **Dockerfile da API** (hoje só existe o do PostgreSQL)
- ⬜ **Deploy** da API e do banco num servidor ou nuvem, com HTTPS
- ⬜ Monitoramento e alertas (depende do health check e dos logs estruturados)

## Documentação

- ✅ README do repositório e do front-end, mais 11 documentos em `index-memory-workspace` (arquitetura, histórico, execução, continuidade, Docker, carga, erros, integração, CI, usuários e este checklist)
- ✅ Histórico de todas as mudanças, etapa por etapa ([02-mudancas.md](02-mudancas.md))
- ✅ Exemplos de requisições com token (`src/PoupeApp.Web/PoupeApp.Web.http`) e Swagger com o botão Authorize
