# Poupe-app

[![CI](https://github.com/rodrigo-teixeira-silva/Poupe-app/actions/workflows/ci.yml/badge.svg)](https://github.com/rodrigo-teixeira-silva/Poupe-app/actions/workflows/ci.yml)

Aplicação de **controle financeiro pessoal**. Ela registra a renda e os gastos de cada mês, organiza os lançamentos por categoria, acompanha compras parceladas e mostra quanto sobra no mês.

O projeto tem duas partes: uma **API .NET 10** com PostgreSQL (`poupe-app-back`) e um **app mobile Expo / React Native** (`poupe-app-Front-end`).

O modelo de dados veio de uma planilha de controle mensal: cada aba de mês ("Janeiro 26", "Novembro 26"...) virou um **mês de referência**, cada linha virou um **lançamento**, e a aba "Parcelas" virou **parcelamentos**.

---

## Sumário

- [Funcionalidades](#funcionalidades)
- [Tecnologias](#tecnologias)
- [Estrutura do repositório](#estrutura-do-repositório)
- [Arquitetura do backend](#arquitetura-do-backend)
- [Modelo de dados](#modelo-de-dados)
- [Como rodar](#como-rodar)
- [API](#api)
- [Testes](#testes)
- [Migrations](#migrations)
- [Como contribuir](#como-contribuir)
- [Documentação detalhada](#documentação-detalhada)
- [Status do projeto](#status-do-projeto)

---

## Funcionalidades

| Funcionalidade | Status |
|---|---|
| **Contas de usuário:** cadastro, login e token; cada usuário tem os próprios dados | ✅ API + tela de login no app |
| Categorias: CRUD, nome único, não exclui categoria em uso | ✅ API (base para refinar) |
| Meses de referência: CRUD, renda copiada da configuração, totais (positivo, pendente, % gasto) | ✅ API (base para refinar) |
| Lançamentos: CRUD por mês, status Pago/Pendente, vínculo com parcela ("3/10") | ✅ API (base para refinar) |
| Parcelamentos: CRUD, valor total, parcelas lançadas e restantes, saldo, quitado | ✅ API (base para refinar) |
| Configuração: consultar e alterar renda base e percentual de alerta | ✅ API (base para refinar) |
| App mobile consumindo a API | ✅ O app usa a API como fonte dos dados |
| Parcelamentos geram os lançamentos de cada mês | ✅ `POST /api/parcelamentos/{id}/lancamentos` + botão no app |
| Filtros (ano, categoria, status) e paginação dos lançamentos | ✅ API |

## Tecnologias

**Backend** (`poupe-app-back`)

| | |
|---|---|
| Plataforma | .NET 10 (LTS), ASP.NET Core Web API |
| Banco de dados | PostgreSQL 17 |
| Acesso a dados | Entity Framework Core 10 + Npgsql |
| Documentação da API | OpenAPI + Swagger UI |
| Testes | xUnit v3 sobre Microsoft.Testing.Platform, EF Core InMemory |
| Ferramentas | `dotnet-ef` (migrations), CSharpier (formatação), Docker |

**Front-end** (`poupe-app-Front-end`)

| | |
|---|---|
| Plataforma | Expo 54, React Native 0.81, React 19 |
| Linguagem | TypeScript 5.9 (`strict`) |
| Dados | API PoupeApp, por um cliente HTTP tipado (`src/api`), com login e token guardado no `expo-secure-store` |
| Telas | Início, Resumo, Mês, Parcelas, Ajustes |

## Estrutura do repositório

```
Poupe-app/
├── README.md                  este arquivo
├── index-memory-workspace/    documentação detalhada (arquitetura, mudanças, execução, Docker)
├── poupe-app-back/            API .NET 10 em Clean Architecture
│   ├── PoupeApp.slnx          solução
│   ├── Directory.Build.props  configuração comum dos projetos (net10.0, nullable...)
│   ├── Directory.Packages.props  versões fixas de todos os pacotes NuGet
│   ├── global.json            SDK .NET 10 + plataforma de testes
│   ├── dotnet-tools.json      ferramentas locais (dotnet-ef, csharpier)
│   ├── docker-compose.yml     sobe o PostgreSQL
│   ├── docker/postgres/       Dockerfile do PostgreSQL
│   ├── scripts/seed/          scripts para popular o banco de desenvolvimento
│   ├── src/
│   │   ├── PoupeApp.Domain/        entidades e regras de negócio
│   │   ├── PoupeApp.Application/   casos de uso, DTOs, interfaces
│   │   ├── PoupeApp.Infra/         EF Core, PostgreSQL, repositórios, migrations (CriacaoInicial)
│   │   └── PoupeApp.Web/           API: um controller por recurso, Program.cs, CORS, configuração
│   └── tests/
│       └── PoupeApp.Tests/         testes de Domain, Application, Infra e da API
└── poupe-app-Front-end/       app Expo / React Native (TypeScript)
    ├── App.tsx                ponto de entrada
    ├── src/screens/           telas (Home, Mes, Parcelas, Resumo, Config)
    ├── src/components/        componentes (modais, Sheet, Meter)
    ├── src/data/seed.ts       dados iniciais vindos da planilha
    ├── src/api/               cliente HTTP da API e sincronização (API ⇄ telas)
    ├── src/store.tsx          estado do app (fila de sincronização com a API)
    └── src/utils.ts           fórmulas da planilha
```

## Arquitetura do backend

O backend segue **Clean Architecture**: as dependências sempre apontam para dentro, em direção ao domínio.

```
   PoupeApp.Web  ──▶  PoupeApp.Application  ──▶  PoupeApp.Domain
        │                     ▲
        └──▶  PoupeApp.Infra ─┘
```

| Camada | Responsabilidade | Pode depender de |
|---|---|---|
| **Domain** | Entidades (`Categoria`, `Lancamento`, `MesReferencia`, `Parcelamento`, `Configuracao`) e cálculos como o positivo do mês e o saldo de parcelas | nada |
| **Application** | Casos de uso (`CategoriaService`), DTOs, interfaces de repositório e `IUnitOfWork`, exceções de negócio | Domain |
| **Infra** | `AppDbContext`, mapeamento das tabelas (`IEntityTypeConfiguration`), valores iniciais do banco, repositórios, migrations | Application |
| **Web** | `Program.cs`, um controller por recurso (base comum `ApiControllerBase`), CORS e a conversão de exceções em respostas HTTP | Application, Infra |

**Caminho de uma requisição:** o controller (Web) chama o serviço (Application), que valida e aplica as regras; o serviço usa o repositório (Infra), que grava no PostgreSQL. A API tem **tratamento global de erros**: qualquer falha vira uma resposta `ProblemDetails` padronizada, com título em português e `traceId`:

| Origem | HTTP |
|---|---|
| `ValidationException`, JSON malformado, `CHECK` do banco | 400 Dados inválidos |
| `NotFoundException`, rota inexistente | 404 Não encontrado |
| `ConflictException`, unicidade ou FK do banco | 409 Conflito |
| Qualquer outro erro | 500, com mensagem genérica (detalhes técnicos só em Development) |

Detalhes em [07-tratamento-de-erros.md](index-memory-workspace/07-tratamento-de-erros.md).

## Modelo de dados

```
Configuracao (registro único)          Categoria
                                           │ 1..N  (não pode ser apagada se tiver lançamentos)
                                           ▼
MesReferencia ──── 1..N (cascade) ───▶ Lancamento ◀──── N..1 (set null) ──── Parcelamento
(único por ano + mês)                  Status: "Pendente" | "Pago"
```

| Tabela | Destaques |
|---|---|
| `Configuracoes` | Renda mensal base (valor inicial R$ 6.000) e percentual de alerta (90%) |
| `Categorias` | Nome único. Começa com 10 categorias: Moradia, Contas, Alimentação, Saúde e bem-estar, Educação, Pessoal, Compras, Impostos, Parcelamentos, Outros |
| `MesesReferencia` | Ano (2000–2100) e mês (1–12), com um único registro por ano + mês; renda base, renda extra e valores à parte |
| `Lancamentos` | Descrição, valor, valor alternativo, status gravado como texto, número da parcela |
| `Parcelamentos` | Valor da parcela, número de parcelas (1–600), mês da primeira parcela (`date`) |

Os valores calculados (total de gastos, positivo, pendente, % gasto, saldo restante, "3/10"...) ficam nas entidades e **não** são gravados no banco.

## Como rodar

### Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), para subir o PostgreSQL. Também dá para usar um PostgreSQL instalado localmente.

### Passo a passo

Todos os comandos são executados em `poupe-app-back/`:

```bash
cd poupe-app-back

# 1. Subir o PostgreSQL e esperar o STATUS mostrar "healthy"
docker compose up -d --build
docker compose ps

# 2. Restaurar as ferramentas locais (dotnet-ef)
dotnet tool restore

# 3. Aplicar as migrations (cria as tabelas, a configuração inicial e as 10 categorias)
dotnet ef database update --project src/PoupeApp.Infra --startup-project src/PoupeApp.Web

# 3b. (Opcional) Carregar a planilha (12 meses, 149 lançamentos, 6 parcelamentos) para um usuário.
#     Antes, crie a conta: no app (Criar conta) ou em POST /api/auth/register.
./scripts/seed/popular-banco.sh voce@exemplo.com                 # Linux/macOS
# .\scripts\seed\popular-banco.ps1 -Email voce@exemplo.com      # Windows (PowerShell)

# 4. Rodar a API
dotnet run --project src/PoupeApp.Web --launch-profile http
```

Depois abra **http://localhost:5211/swagger**. Os dados exigem login: crie uma conta em `POST /api/auth/register`, faça login em `POST /api/auth/login`, clique em **Authorize** e cole o `accessToken`.

### Front-end (app mobile)

Pré-requisitos: [Node.js](https://nodejs.org/) LTS e o app **Expo Go** no celular (ou um emulador Android/iOS).

```bash
cd poupe-app-Front-end

npm ci                          # instala as dependências exatas do package-lock.json
cp .env.example .env.local      # endereço da API (ajuste conforme a tabela abaixo)
npx expo start                  # leia o QR code com o Expo Go, ou tecle "a" (Android) / "i" (iOS)
npm run typecheck               # checagem de tipos do TypeScript
```

O app lê e grava tudo na **API**, então ela precisa estar rodando. O endereço vai em `EXPO_PUBLIC_API_URL`, no `.env.local`:

| Onde o app roda | Endereço da API | Perfil da API |
|---|---|---|
| Navegador (Expo Web) ou simulador iOS | `http://localhost:5211` | `http` |
| Emulador Android | `http://10.0.2.2:5211` | `http` |
| Celular físico (Expo Go) | `http://<IP-do-computador>:5211` | `lan` (e liberar a porta 5211 no firewall) |

Detalhes em [08-integracao-app-api.md](index-memory-workspace/08-integracao-app-api.md).

> A pasta `node_modules` **não é versionada**. Ela é criada pelo `npm ci` em cada máquina.

### Configuração

A connection string fica em `src/PoupeApp.Web/appsettings.json` e já aponta para o container do Docker:

```
Host=localhost;Port=5432;Database=poupe-app;Username=postgres;Password=postgres
```

> ⚠️ Essas credenciais servem **apenas para desenvolvimento**. Para outros ambientes, use *user secrets* ou variáveis de ambiente, por exemplo `ConnectionStrings__DefaultConnection=...`.

| Perfil | URLs |
|---|---|
| `http` | http://localhost:5211 |
| `https` | https://localhost:7105 e http://localhost:5211 |
| `lan` | http://0.0.0.0:5211 (aceita conexões da rede, para testar no celular) |

## API

Com a API rodando em ambiente de desenvolvimento:

| URL | Descrição |
|---|---|
| `/` | Redireciona para o Swagger |
| `/swagger` | Swagger UI |
| `/openapi/v1.json` | Documento OpenAPI |

### Endpoints

Todos assíncronos, com um controller por recurso. **Todos exigem login** (`Authorization: Bearer <token>`), exceto os de `/api/auth`; sem token, a resposta é 401. Cada usuário só enxerga e altera os próprios dados.

| Método | Rota | Descrição | Respostas |
|---|---|---|---|
| **Autenticação** | | | |
| `POST` | `/api/auth/register` | Cria a conta `{ email, password }` | 200, 400 |
| `POST` | `/api/auth/login` | Devolve `accessToken` (1 hora) e `refreshToken` | 200, 401 |
| `POST` | `/api/auth/refresh` | Renova o token `{ refreshToken }` | 200, 401 |
| `GET` | `/api/auth/manage/info` | E-mail do usuário logado | 200, 401 |

Detalhes em [10-usuarios-e-login.md](index-memory-workspace/10-usuarios-e-login.md).

| Método | Rota | Descrição | Respostas |
|---|---|---|---|
| **Categorias** | | | |
| `GET` | `/api/categorias` | Lista em ordem alfabética | 200 |
| `GET` | `/api/categorias/{id}` | Busca uma categoria | 200, 404 |
| `POST` | `/api/categorias` | Cria `{ "nome" }` | 201, 400, 409 |
| `PUT` | `/api/categorias/{id}` | Renomeia `{ "nome" }` | 200, 400, 404, 409 |
| `DELETE` | `/api/categorias/{id}` | Exclui (409 se tiver lançamentos) | 204, 404, 409 |
| **Meses** | | | |
| `GET` | `/api/meses?ano=2026` | Lista os meses (filtro de ano opcional), com os totais | 200 |
| `GET` | `/api/meses/{id}` | Busca um mês com os totais | 200, 404 |
| `POST` | `/api/meses` | Cria `{ ano, mes, rendaBase?, rendaExtra, valoresAParte }`; sem `rendaBase`, copia a da configuração | 201, 400, 409 |
| `PUT` | `/api/meses/{id}` | Altera `{ rendaBase, rendaExtra, valoresAParte }` | 200, 400, 404 |
| `DELETE` | `/api/meses/{id}` | Exclui o mês **e os lançamentos dele** | 204, 404 |
| **Lançamentos** | | | |
| `GET` | `/api/lancamentos?ano=&categoriaId=&status=&pagina=&tamanhoPagina=` | Lista com filtros opcionais; sem `pagina`, devolve tudo. O total vai no cabeçalho `X-Total-Count`. O app usa `?ano=2026` ao abrir | 200, 400 |
| `GET` | `/api/meses/{mesId}/lancamentos` | Lançamentos de um mês | 200, 404 |
| `GET` | `/api/lancamentos/{id}` | Busca um lançamento (com mês, categoria e parcela "3/10") | 200, 404 |
| `POST` | `/api/lancamentos` | Cria `{ descricao, valor, valorAlternativo?, status, mesReferenciaId, categoriaId, parcelamentoId?, numeroParcela? }` | 201, 400 |
| `PUT` | `/api/lancamentos/{id}` | Altera (mesmo corpo do POST) | 200, 400, 404 |
| `PATCH` | `/api/lancamentos/{id}/status` | Só o status `{ "status": "Pago" }` | 200, 400, 404 |
| `DELETE` | `/api/lancamentos/{id}` | Exclui | 204, 404 |
| **Parcelamentos** | | | |
| `GET` | `/api/parcelamentos` | Lista, com parcelas lançadas/restantes, saldo e quitado | 200 |
| `GET` | `/api/parcelamentos/{id}` | Busca um parcelamento | 200, 404 |
| `POST` | `/api/parcelamentos/{id}/lancamentos` | Cria um lançamento (Pendente) por parcela, no mês certo, criando os meses que faltam. Não duplica se rodar de novo. Corpo opcional `{ categoriaId }`; o padrão é "Parcelamentos" | 200, 400, 404 |
| `POST` | `/api/parcelamentos` | Cria `{ descricao, valorParcela, numeroParcelas, primeiraParcela: "2026-01-01" }` | 201, 400 |
| `PUT` | `/api/parcelamentos/{id}` | Altera (mesmo corpo do POST) | 200, 400, 404 |
| `DELETE` | `/api/parcelamentos/{id}` | Exclui; os lançamentos ligados ficam, sem o vínculo | 204, 404 |
| **Configuração** | | | |
| `GET` | `/api/configuracao` | Renda mensal base e percentual de alerta | 200 |
| `PUT` | `/api/configuracao` | Altera `{ rendaMensalBase, percentualAlerta }` (0.9 = 90%) | 200, 400 |

O `status` dos lançamentos é texto no JSON: `"Pago"` ou `"Pendente"`.

Exemplo:

```http
POST http://localhost:5211/api/categorias
Content-Type: application/json

{ "nome": "Lazer" }
```

```json
HTTP/1.1 201 Created
Location: http://localhost:5211/api/Categorias/11

{ "id": 11, "nome": "Lazer" }
```

O arquivo `src/PoupeApp.Web/PoupeApp.Web.http` tem requisições prontas para usar no VS Code ou no Visual Studio.

## Testes

Os testes **não precisam de PostgreSQL**: eles usam um banco em memória e geram o SQL do PostgreSQL sem abrir conexão.

```bash
cd poupe-app-back

dotnet test PoupeApp.slnx                                        # todos os testes
dotnet test PoupeApp.slnx -- --filter-class "*CategoriaServiceTests"   # uma classe
dotnet test PoupeApp.slnx --coverage --coverage-output-format cobertura  # com cobertura
```

| Pasta | O que cobre |
|---|---|
| `tests/PoupeApp.Tests/Domain` | Cálculos do mês, das parcelas e dos lançamentos |
| `tests/PoupeApp.Tests/Application` | Caso de uso de Categorias: validações, conflitos e 404 |
| `tests/PoupeApp.Tests/Infra` | Valores iniciais, relacionamentos, índices, o script SQL gerado para o PostgreSQL e a tradução de erros do banco |
| `tests/PoupeApp.Tests/Web` | A API real em memória (`WebApplicationFactory`): tratamento global de erros |

## Migrations

As migrations ficam na **Infra** (`src/PoupeApp.Infra/Persistence/Migrations`), e a **Web** é o projeto de inicialização:

```bash
# A migration inicial (CriacaoInicial) já existe; para aplicá-la, basta o "database update" abaixo

# Criar uma migration depois de alterar uma entidade ou um mapeamento
dotnet ef migrations add NomeDaMudanca --project src/PoupeApp.Infra --startup-project src/PoupeApp.Web

# Aplicar no banco
dotnet ef database update --project src/PoupeApp.Infra --startup-project src/PoupeApp.Web

# Desfazer a última migration (se ainda não foi aplicada)
dotnet ef migrations remove --project src/PoupeApp.Infra --startup-project src/PoupeApp.Web

# Gerar o script SQL
dotnet ef migrations script --project src/PoupeApp.Infra --startup-project src/PoupeApp.Web -o migration.sql
```

## Como contribuir

### Branches

| Branch | Uso |
|---|---|
| `main` | Versão estável |
| `develop` | Integração do desenvolvimento. Abra os pull requests para cá |

### Adicionar uma funcionalidade

Siga o padrão de **Categorias**, que é a implementação de referência:

1. **Domain**: use ou ajuste a entidade em `Entities/`.
2. **Application**: crie a interface do repositório em `Common/Interfaces/`, os DTOs e o serviço em uma pasta da funcionalidade, e registre o serviço em `DependencyInjection.cs`.
3. **Infra**: implemente o repositório em `Persistence/Repositories/`, registre-o em `DependencyInjection.cs` e ajuste o mapeamento em `Persistence/Configurations/` se precisar.
4. **Web**: crie um controller fino, que só chama o serviço.
5. **Testes**: adicione testes em `tests/PoupeApp.Tests/`.
6. **Migration**: crie uma, se o modelo do banco mudou.

### Regras

- O Domain não depende de nenhum projeto nem pacote.
- A Application não conhece EF Core nem Npgsql.
- Todo mapeamento de banco fica em `Infra/Persistence/Configurations`. Propriedades calculadas novas precisam de `builder.Ignore(...)`.
- As versões de pacotes ficam só em `Directory.Packages.props`. No `.csproj`, use `<PackageReference Include="..." />`, sem `Version`.
- Antes de abrir um PR, rode `dotnet build PoupeApp.slnx` (deve sair sem avisos) e `dotnet test PoupeApp.slnx`. O **GitHub Actions** roda os mesmos passos (e o typecheck do front) em cada pull request; veja [09-ci.md](index-memory-workspace/09-ci.md).
- Para formatar o código: `dotnet csharpier format .`
- Corretor ortográfico: o `cspell.json` na raiz configura a extensão *Code Spell Checker* para inglês e português. Instale também a extensão de português que o VS Code recomenda ao abrir o projeto. Identificadores sem acento (`Lancamento`, `Configuracao`...) já estão na lista de palavras; para incluir outra, use a correção rápida *Add to workspace settings* ou edite o `cspell.json`.

## Documentação detalhada

A pasta [`index-memory-workspace/`](index-memory-workspace/README.md) traz:

| Documento | Conteúdo |
|---|---|
| [01-arquitetura.md](index-memory-workspace/01-arquitetura.md) | Camadas, dependências, árvore de pastas e modelo de dados |
| [02-mudancas.md](index-memory-workspace/02-mudancas.md) | Histórico de tudo o que mudou no backend e por quê |
| [03-como-rodar.md](index-memory-workspace/03-como-rodar.md) | Execução, testes, migrations e problemas comuns |
| [04-guia-de-continuidade.md](index-memory-workspace/04-guia-de-continuidade.md) | Receita de nova funcionalidade e próximos passos |
| [05-docker.md](index-memory-workspace/05-docker.md) | Comandos do Docker: subir, logs, psql, backup |
| [06-popular-banco.md](index-memory-workspace/06-popular-banco.md) | Scripts para popular o banco com os dados da planilha |
| [07-tratamento-de-erros.md](index-memory-workspace/07-tratamento-de-erros.md) | Tratamento global de erros da API |
| [08-integracao-app-api.md](index-memory-workspace/08-integracao-app-api.md) | Integração do app com a API, CORS e as regras de status e renda base |
| [09-ci.md](index-memory-workspace/09-ci.md) | GitHub Actions: o que é verificado em cada PR |
| [10-usuarios-e-login.md](index-memory-workspace/10-usuarios-e-login.md) | Multiusuário: login, token, isolamento dos dados e segurança |
| [11-checklist.md](index-memory-workspace/11-checklist.md) | **Checklist:** o que está pronto e o que falta |

## Status do projeto

🚧 **Em desenvolvimento.** A lista completa do que está pronto e do que falta está no [checklist](index-memory-workspace/11-checklist.md).

- ✅ Backend estruturado em Clean Architecture, compilando sem avisos e com 127 testes passando (unitários e de integração).
- ✅ Tratamento global de erros com respostas `ProblemDetails` padronizadas.
- ✅ Swagger/OpenAPI, Docker do PostgreSQL e `dotnet-ef` configurados.
- ✅ Migration inicial `CriacaoInicial` criada (5 tabelas + dados iniciais).
- ✅ App mobile Expo / React Native com as telas Início, Resumo, Mês, Parcelas e Ajustes.
- ✅ API com CRUD completo das 5 entidades, toda assíncrona (base pronta para o dev refinar).
- ✅ App integrado à API (cliente HTTP, CORS para o Expo Web, perfil `lan` para testar no celular).
- ✅ GitHub Actions validando backend e front-end em cada pull request.
- ✅ Multiusuário: cadastro, login e token, com os dados isolados por usuário (filtro global no EF Core).
- ⏳ Antes de publicar: HTTPS, limite de tentativas de login, envio de e-mail e proteção da `main` no GitHub.
