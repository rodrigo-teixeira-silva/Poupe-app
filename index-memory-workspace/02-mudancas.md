# 02: Mudanças feitas no backend

Registro de tudo o que mudou em `poupe-app-back` desde o clone de
`https://github.com/rodrigo-teixeira-silva/Poupe-app.git` (último commit: `49d8686 update`).

> As mudanças estão no *stage* do git, mas **não foram commitadas**. Use `git status` / `git diff --cached` para revisar.

## Etapa 1: o projeto não compilava (17 erros)

Do jeito que veio do GitHub, `dotnet build` falhava. Eram três causas:

| Problema | Correção |
|---|---|
| `Context/appdbContextClass.cs` era uma cópia quebrada do `AppDbContext`: herdava de `DbPoupeApp.Context`, um tipo que não existe, e declarava `DbSet<StatusLancamento>` (um enum) e `DbSet<AppContext>` | Arquivo **removido**. O `AppDbContext` válido continuou existindo |
| `Models/StatusLancamento.cs` estava no namespace `Api_net_9.Models`, enquanto as outras entidades usavam `PoupeApp.Models` | Namespace corrigido |
| `Controllers/WeatherForecastController.cs` era sobra do template e usava a classe `WeatherForecast`, que tinha sido apagada | Arquivo **removido**, junto com a requisição `/weatherforecast` do `.http` |

Também não existia nenhum teste. Foi criado um projeto xUnit, que depois virou `tests/PoupeApp.Tests`.

## Etapa 2: reorganização em Clean Architecture

### Arquivos movidos (o histórico foi mantido com `git mv`)

| Antes | Depois |
|---|---|
| `Models/Categoria.cs` | `src/PoupeApp.Domain/Entities/Categoria.cs` |
| `Models/Configuracao .cs` (nome com espaço) | `src/PoupeApp.Domain/Entities/Configuracao.cs` |
| `Models/Lancamento.cs` | `src/PoupeApp.Domain/Entities/Lancamento.cs` |
| `Models/MesReferencia .cs` (nome com espaço) | `src/PoupeApp.Domain/Entities/MesReferencia.cs` |
| `Models/Parcelamentos.cs` | `src/PoupeApp.Domain/Entities/Parcelamento.cs` (nome do arquivo agora igual ao da classe) |
| `Models/StatusLancamento.cs` | `src/PoupeApp.Domain/Enums/StatusLancamento.cs` |
| `Models/AppDbContext.cs` | `src/PoupeApp.Infra/Persistence/AppDbContext.cs` |
| `Program.cs`, `appsettings*.json`, `Properties/` | `src/PoupeApp.Web/` |
| `poupe-app-back.csproj` | `src/PoupeApp.Web/PoupeApp.Web.csproj` |
| `poupe-app-back.http` | `src/PoupeApp.Web/PoupeApp.Web.http` |
| `PoupeApi.slnx` | `PoupeApp.slnx` |

### Mudanças de código

**Domain (entidades)**
- Namespaces: `PoupeApp.Models` passou a ser `PoupeApp.Domain.Entities` / `PoupeApp.Domain.Enums`.
- Saíram os atributos de banco (`[Table]`, `[Key]`, `[Column(TypeName=...)]`, `[StringLength]`, `[Required]`, `[Range]`, `[NotMapped]`). Agora o Domain não depende de nada relacionado à persistência. Todas essas regras foram para a Infra (ver abaixo), sem perder nenhuma.
- Os construtores que só criavam a coleção `Lancamentos` foram trocados por um inicializador de propriedade. O comportamento é o mesmo.
- `Parcelamento` ganhou o método `ParcelasLancadasEm(DateTime data)`. A propriedade `ParcelasLancadas` continua igual (usa a data de hoje), mas agora o cálculo pode ser testado com datas fixas.
- Os cálculos (Positivo, Pendente, SaldoRestante, ParcelaTexto...) ficaram **idênticos** aos originais.

**Infra (persistência)**
- `AppDbContext`: o `OnModelCreating` grande virou um arquivo `IEntityTypeConfiguration<T>` por entidade em `Persistence/Configurations/`, carregados com `ApplyConfigurationsFromAssembly`. Ele também implementa `IUnitOfWork`.
- Regras que estavam em atributos e no `OnModelCreating` e foram mantidas: nomes das tabelas, tamanhos de texto, campos obrigatórios, Status gravado como texto, índices únicos (Categoria.Nome e MesReferencia Ano+Mes), comportamentos de exclusão (Restrict, Cascade, SetNull) e seeds (Configuração e 10 categorias).
- `[Column(TypeName = "decimal(18,2)")]` virou `HasPrecision(18, 2)`, que é independente do banco. No PostgreSQL vira `numeric(18,2)`.
- **Novos no banco**:
  - os antigos `[Range]` viraram restrições `CHECK` (Ano 2000..2100, Mes 1..12, NumeroParcelas 1..600). Antes eles não chegavam ao banco.
  - `Parcelamento.PrimeiraParcela` passou a ser `date`, sem hora nem fuso. Isso evita o erro do Npgsql com `DateTime` sem fuso em colunas `timestamptz`.
- Novos: `CategoriaRepository` e `DependencyInjection.AddInfra()`, que registra o `UseNpgsql` com a connection string `DefaultConnection`.

**Application (novo)**
- Interfaces `IUnitOfWork` e `ICategoriaRepository`.
- Exceções de negócio `ValidationException`, `NotFoundException` e `ConflictException`.
- Caso de uso `CategoriaService`: listar, obter por id e criar (valida nome vazio, limite de 100 caracteres e duplicidade sem diferenciar maiúsculas).
- `DependencyInjection.AddApplication()`.

**Web**
- `Program.cs` agora chama `AddApplication()` e `AddInfra(...)`. Antes, o `AppDbContext` **nunca era registrado**, ou seja, a API não tinha acesso ao banco.
- Novo `CategoriasController` (`GET /api/categorias`, `GET /api/categorias/{id}`, `POST /api/categorias`).
- Novo `ApplicationExceptionHandler` mais `AddProblemDetails()`: as exceções de negócio viram respostas 400, 404 ou 409.
- O título do Swagger passou de "poupe-app-back v1" para "PoupeApp API v1".
- O `.http` traz exemplos de Categorias no lugar do WeatherForecast.

### Arquivos de configuração

| Arquivo | Mudança |
|---|---|
| `PoupeApp.slnx` | Antes apontava para `src/PoupeApi.Api/PoupeApi.Api.csproj`, que não existia. Agora lista os 5 projetos reais |
| `launch.json` | Caminho corrigido para `src/PoupeApp.Web/PoupeApp.Web.csproj` |
| `dotnet-tools.json` | Adicionado `dotnet-ef` 10.0.15 como ferramenta local (o `csharpier` foi mantido) |
| `Directory.Build.props` | **Novo**: `net10.0`, `Nullable` e `ImplicitUsings` em um só lugar |
| `docker-compose.yml` | **Novo**: PostgreSQL 17 com as mesmas credenciais do `appsettings.json` |
| `global.json`, `.gitignore` | Sem mudança nesta etapa (ver Etapas 3 e 5) |

### Testes: 49, todos passando

| Arquivo | O que cobre |
|---|---|
| `Domain/EntidadesTests.cs` | Totais e positivo do mês, valores à parte fora do positivo, divisão por renda zero, parcelas lançadas e restantes (com data de hoje e com datas fixas), parcelamento quitado, texto "3/10" e status padrão |
| `Application/CategoriaServiceTests.cs` | Listagem ordenada, 404, criação com `Trim`, nome vazio ou longo (400), nome duplicado (409) |
| `Infra/AppDbContextTests.cs` | Seeds, Status como texto, índice único Ano+Mes, regras de exclusão e gravar e ler um lançamento com as relações |
| `Infra/PostgresModelTests.cs` | Gera o SQL real do PostgreSQL **sem precisar de banco** e confere tabelas, tipos, CHECKs, índices e se as propriedades calculadas ficaram fora |

## Verificações feitas

- `dotnet build PoupeApp.slnx`: 0 erros, 0 avisos.
- `dotnet test PoupeApp.slnx`: 49 de 49 aprovados.
- `dotnet ef migrations add ...`: gerou a migration corretamente. Ela foi **apagada em seguida**, para que a primeira migration seja criada por você.
- `dotnet run`: a API sobe; `/` redireciona para `/swagger` (200); o OpenAPI lista `/api/Categorias` e `/api/Categorias/{id}`.
- **Não verificado com banco real**: esta máquina não tem PostgreSQL nem Docker, então `GET /api/categorias` devolveu 500 (falha de conexão). Com o banco rodando e a migration aplicada, ele deve devolver as 10 categorias.

## Etapa 3: limpeza da estrutura

| Item removido | Motivo |
|---|---|
| Pasta vazia `Models/` | Ficou vazia depois que os arquivos foram movidos |
| `aspnetcore-localhost-...pem` | Arquivo de certificado vazio (0 bytes) que estava versionado sem necessidade. Foi removido com `git rm`, e `*.pem` entrou no `.gitignore` para que certificados locais não voltem ao repositório |
| Pastas `bin/` e `obj/` | Sobras de builds anteriores, incluindo as da estrutura antiga. O git já as ignorava; elas são recriadas a cada build |

Depois da limpeza, foi feito um build do zero (`dotnet tool restore`, `restore`, `build` e `test`): **0 erros, 0 avisos e 49 de 49 testes aprovados**.

## Etapa 4: Dockerfile do PostgreSQL

- **Novo** `docker/postgres/Dockerfile`: imagem mínima baseada em `postgres:17-alpine`. Ela já define o banco `poupe-app` e o usuário e a senha `postgres` (os mesmos do `appsettings.json`) e tem um `HEALTHCHECK` com `pg_isready`.
- `docker-compose.yml` passou a montar essa imagem (`build: ./docker/postgres`) em vez de usar `postgres:17` com as variáveis declaradas no próprio compose.
- A imagem **não foi testada nesta máquina**, porque o Docker não está instalado aqui.

## Etapa 5: pacotes atualizados e versões fixadas

**Central Package Management.** Foi criado o `Directory.Packages.props` com a versão de todos os pacotes, sem curinga (antes havia vários `10.*`, que podiam baixar patches diferentes em cada máquina). Os `.csproj` deixaram de ter o atributo `Version`.

| Pacote | Antes | Depois |
|---|---|---|
| Pacotes `Microsoft.*` do .NET 10 (OpenApi, EF Core Design/InMemory, Abstractions) | `10.*` / 10.0.15 | **10.0.15** (fixo; último patch do .NET 10) |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | `10.*` | **10.0.4** (fixo) |
| `Swashbuckle.AspNetCore.SwaggerUI` | 9.0.6 | **11.0.1** |
| `xunit` (marcado como *Legacy* no NuGet) | 2.9.3 | trocado por **`xunit.v3` 4.0.3** |
| `Microsoft.NET.Test.Sdk` 17.14.1, `xunit.runner.visualstudio` 3.1.4 | presentes | **removidos**: eram do VSTest, o motor antigo de testes |
| `coverlet.collector` 6.0.4 | presente | trocado por **`Microsoft.Testing.Extensions.CodeCoverage` 18.12.0** |

**Por que a plataforma de testes mudou.** O `xunit.v3` 4.x roda sobre o *Microsoft.Testing.Platform* (MTP), e o SDK do .NET 10 recusa o `dotnet test` nesse caso, a menos que o MTP seja ativado. Por isso:
- o `global.json` ganhou `"test": { "runner": "Microsoft.Testing.Platform" }`;
- o projeto de testes passou a ter `<OutputType>Exe</OutputType>` (no xUnit v3, o projeto de testes é um executável);
- os pacotes do VSTest (`Test.Sdk`, `runner.visualstudio`, `coverlet.collector`) saíram, porque não funcionam com o MTP.

**Ajuste nos testes.** O analisador do xUnit v3 (regra xUnit1051) pede que as chamadas assíncronas recebam o token de cancelamento do teste. O `CategoriaServiceTests` passou a usar `TestContext.Current.CancellationToken`. Os testes em si não mudaram.

**Mantidos na linha 10.x de propósito.** O NuGet já oferece 11.0.0 para os pacotes `Microsoft.*` e para o Npgsql, mas essas versões são do .NET 11. O projeto usa .NET 10, a versão LTS, e migrar exigiria trocar o SDK e o `TargetFramework` da solução inteira.

**Verificado depois da mudança:** restore e build do zero com 0 avisos e 0 erros; 49 de 49 testes aprovados; cobertura gerada com `--coverage`; a API sobe com o Swagger 11 (`/swagger` e `/openapi/v1.json` respondem 200); `dotnet list package --vulnerable` e `--deprecated` não apontam nada.

## Etapa 6: front-end e migration do outro dev, e correções

O PR #1 (`develop` → `main`) foi mesclado, e o commit `81cf3ab Update front end` trouxe:

- a **migration `CriacaoInicial`** (`src/PoupeApp.Infra/Persistence/Migrations`), que cria as 5 tabelas e insere os dados iniciais. Ela foi conferida com `dotnet ef migrations has-pending-model-changes`, que confirmou que não há diferença em relação ao modelo;
- o **app mobile** em `poupe-app-Front-end` (Expo 54, React Native 0.81, TypeScript), no lugar do submódulo quebrado `pupe-app-Front-end`, que foi removido;
- um comentário no `docker-compose.yml` com o comando para listar as tabelas.

**Problemas corrigidos depois do merge:**

| Problema | Correção |
|---|---|
| `node_modules` versionado: 22.173 arquivos, que deixavam o repositório pesado e as operações do git lentas | Removido do git com `git rm --cached` (os arquivos continuam no disco); agora é recriado com `npm ci` |
| `.expo/` (cache), `.idea/` (IDE) e `.deep-copilot/` (logs de sessão de uma ferramenta de IA) versionados | Removidos do git da mesma forma |
| O front-end não tinha `.gitignore` | Criado `poupe-app-Front-end/.gitignore` no padrão do Expo (dependências, caches, builds nativos, credenciais de assinatura, `.env` locais, IDEs) |
| `npm run typecheck` falhava com 2 erros: os meses 11 e 12 do `src/data/seed.ts` usavam a chave antiga `caju` em vez de `valoresAParte` | Chaves renomeadas. Na prática, isso deixava os "valores à parte" de novembro e dezembro vazios e fazia o total do ano na tela Resumo virar `NaN` |
| A documentação dizia que não havia migration e descrevia o front-end como submódulo quebrado | README e `index-memory-workspace` atualizados |

> Os arquivos removidos do versionamento **continuam no histórico do git** (commit `81cf3ab`). Isso não atrapalha o uso normal, mas o repositório continua grande para quem clona. Limpar o histórico exige reescrevê-lo (`git filter-repo`) e forçar o push, o que afeta todos os colaboradores. Por isso, isso não foi feito.

**Verificado:** backend com 0 avisos, 0 erros e 49 de 49 testes; front-end com `npm ci` limpo (629 pacotes, a partir de uma cópia só com os arquivos versionados) e `npm run typecheck` sem erros.

## Etapa 7: revisão do front-end

Uma revisão completa do commit `81cf3ab` encontrou e corrigiu:

| Problema | Correção |
|---|---|
| `react-native` 0.81.4, mas o Expo SDK 54 espera 0.81.5 (`expo install --check` acusava a diferença) | Atualizado com `expo install --fix`, o mesmo comando recomendado no README do front-end |
| `npm audit`: 13 vulnerabilidades (1 crítica, 4 altas), todas em ferramentas internas do Expo (CLI e bundler) | `npm audit fix` (sem `--force`) corrigiu a crítica e caiu para 9. As 9 restantes só somem atualizando o Expo para o SDK 58, uma mudança grande que ficou de fora |
| **Bug no valor digitado:** `parseValor` tratava todo ponto como milhar. Como o teclado `decimal-pad` de muitos Android mostra ponto como decimal, digitar `12.50` gravava R$ 1.250,00 | `parseValor` passou a aceitar `12,50`, `12.50`, `1.234,56`, `1.234` e `R$ 1.500,00`. Os 14 formatos testados deram o valor certo |

**Conferido e sem problema:** os logs `.deep-copilot` e os arquivos `.idea` que ficaram no histórico não têm senhas nem chaves; as fórmulas de `src/utils.ts` batem com as do Domain do backend; o seed tem os 12 meses; a configuração do Expo (`app.json`, `babel.config.js`, `tsconfig.json`) segue o padrão.

**Verificado:** `npm ci` limpo, `expo install --check` sem pendências, `npm run typecheck` sem erros e `expo export --platform android` gerando o bundle sem erros.

## Etapa 8: renda base por mês no app (mesma regra do backend)

**Antes:** o app calculava todos os meses com a renda base atual dos Ajustes. Mudar a renda alterava também os meses que já tinham passado, inclusive o positivo e o % gasto do histórico.

**Agora:** a regra é a mesma do backend, em que cada `MesReferencia` guarda a sua `RendaBase`.

| Arquivo | Mudança |
|---|---|
| `src/types.ts` | `MonthData.rendaBase?` (opcional): a renda base própria do mês. Sem valor, o mês segue a configuração |
| `src/utils.ts` | `ANO = 2026`; `rendaBaseDoMes()` (a do mês ou a da configuração); `mesesPassados()`; `congelarMesesPassados()`; `monthStats` passou a usar a renda do mês |
| `src/store.tsx` | Ao mudar a renda base em Ajustes, os meses que **já passaram** e ainda não tinham renda própria recebem a renda **antiga**. O mês atual e os próximos seguem a nova |
| `src/components/MonthModal.tsx` | Novo campo "Renda base do mês", para corrigir um mês específico. Só grava se o valor for alterado; abrir o modal de um mês futuro para mudar a renda extra não "prende" a renda dele |
| `src/screens/MesScreen.tsx` | Passa a renda efetiva do mês para o modal |
| `src/screens/ConfigScreen.tsx` | Texto de ajuda: "Vale para o mês atual e os próximos. Os meses que já passaram mantêm a renda que tinham." |

**Compatibilidade:** os dados já salvos no aparelho continuam funcionando. Como os meses antigos não têm `rendaBase`, eles seguem a configuração, exatamente como antes, até a próxima mudança de renda. O "restaurar dados da planilha" também segue funcionando.

**Verificado:** 13 cenários testados contra o `utils.ts` real (compilado com o TypeScript do projeto): meses passados ficam com a renda antiga, dezembro segue a nova, um mês com renda própria não é sobrescrito, uma segunda mudança de renda não altera os meses já fixados, e as viradas de ano (2025 e 2027) se comportam como esperado. Além disso, `npm run typecheck` passa sem erros e o bundle Android é gerado sem erros.

## Etapa 9: scripts para popular o banco

Novos arquivos em `poupe-app-back/scripts/seed/` (detalhes em [06-popular-banco.md](06-popular-banco.md)):

| Arquivo | Função |
|---|---|
| `gerar-seed.js` | Lê o `seed.ts` do front-end e gera o SQL da carga |
| `popular-banco.sql` | Carga gerada: 6 parcelamentos, 12 meses e 149 lançamentos, em uma única transação que pode ser repetida |
| `limpar-dados.sql` | Volta ao estado pós-migration |
| `popular-banco.ps1` / `popular-banco.sh` | Comando para Windows e Linux/macOS. Usam o container `poupe-postgres` se estiver rodando; senão, o `psql` local |

Também foi criado na raiz um `.gitattributes`, que força fim de linha LF nos `.sh` para eles funcionarem no Linux. O `.ps1` é salvo em UTF-8 com BOM, para o Windows PowerShell 5.1 ler os acentos.

**Verificado no PostgreSQL 17 local:**
- a carga rodou pelo `.ps1` (duas vezes, com o mesmo resultado) e pelo `.sh`, incluindo o `--limpar`;
- renda, gastos e positivo dos 12 meses são iguais aos do app;
- os acentos e os 25 vínculos com parcelamentos estão corretos;
- com um erro proposital no meio da carga, nada foi gravado e o script saiu com erro;
- com a senha errada, os dois scripts falham com código de erro;
- a API lê os dados carregados sem erros.

## Etapa 10: tratamento global de erros

Antes, só as 3 exceções de negócio viravam 400/404/409. Qualquer outro erro, inclusive os do banco, caía na resposta padrão do ASP.NET: um 500 em inglês, e rotas inexistentes voltavam sem corpo. Agora toda falha vira um `ProblemDetails` padronizado (detalhes em [07-tratamento-de-erros.md](07-tratamento-de-erros.md)).

| Camada | Mudança |
|---|---|
| Application | As exceções `ValidationException`, `NotFoundException` e `ConflictException` aceitam a exceção original (`innerException`) |
| Infra | Novo `ErrosDoBanco`: traduz erros do PostgreSQL (unicidade, FK, CHECK, NOT NULL, tamanho, concorrência) em exceções da Application. `AppDbContext.SaveChangesAsync` passou a usá-lo |
| Web | `Middleware/ApplicationExceptionHandler.cs` foi substituído por `ErrorHandling/GlobalExceptionHandler.cs`, que trata **todas** as exceções. Novo `ErrorHandling/TratamentoDeErros.cs` com `AddTratamentoDeErros()` e `UseTratamentoDeErros()`, que configuram títulos em português, `instance` e `UseStatusCodePages` |
| Web | `Program.cs` termina com `public partial class Program;`, para os testes de integração |
| Testes | `Microsoft.AspNetCore.Mvc.Testing` 10.0.15; o projeto de testes passa a referenciar a Web; nova `ApiFactory` e 18 testes novos (67 no total) |

**Verificado:**
- build com 0 avisos e 0 erros, e 67 de 67 testes;
- no PostgreSQL real, pelo `AppDbContext`: categoria duplicada e exclusão de categoria com lançamentos viraram `ConflictException`; mês 13, parcelamento com 0 parcelas e descrição longa demais viraram `ValidationException`; nada foi gravado;
- um teste encontrou e corrigiu um caso: um cliente que envia `Accept: text/html` recebia JSON sem o título, o `traceId` e o `instance`.

## Etapa 11: endpoint de Lançamentos com dependências agrupadas

- **Application:** `ILancamentoRepository`, `Lancamentos/LancamentoDto` (inclui ano, mês, nome da categoria e o texto da parcela, "3/10"), `ILancamentoService` e `LancamentoService` (lança `NotFoundException`). O serviço é registrado em `AddApplication()`.
- **Infra:** `LancamentoRepository.ObterPorIdAsync`, que carrega mês, categoria e parcelamento (`Include`). É registrado em `AddInfra()`.
- **Web:** `LancamentosController` com `GET /api/lancamentos/{id}`. As dependências ficam no `record LancamentosDependencias`, declarado no nível do namespace e registrado no `Program.cs` (padrão descrito no guia de continuidade).
- **Testes:** 3 novos (70 no total): o `record` é resolvido pela injeção de dependência, um id existente volta com 200 e os dados, e um inexistente volta com 404 pelo tratamento global.
- **Verificado no PostgreSQL populado:** `GET /api/lancamentos/8` devolve a TV de janeiro com a parcela "3/10"; `GET /api/lancamentos/99999` devolve 404 em `ProblemDetails`.

## Etapa 12: CategoriasController no padrão de dependências agrupadas

- `CategoriasController` passou a receber `record CategoriasDependencias(ICategoriaService Categorias)`, declarado no nível do namespace e registrado no `Program.cs`.
- `LancamentosDependencias` ficou só com o que a controller usa (`ILancamentoService`). Antes, também tinha `ICategoriaService` e `ILogger`, que não eram usados e eram criados em toda requisição.
- O teste de registro dos `records` cobre as duas controllers (71 testes no total).

## Etapa 13: controller único para toda a API

Por decisão do dev responsável, a API passou a ter **um único controller**.

| Antes | Depois |
|---|---|
| `CategoriasController.cs` + `CategoriasDependencias` | `PoupeAppController.cs` (movido com `git mv`, para manter o histórico) |
| `LancamentosController.cs` + `LancamentosDependencias` | Endpoints na `#region Lançamentos` do mesmo arquivo |
| Dois `records` registrados no `Program.cs` | Um só: `PoupeAppDependencias(ICategoriaService, ILancamentoService)` |
| Rotas por `[Route("api/[controller]")]` | `[Route("api")]` na classe e a rota completa em cada endpoint |

- **As URLs não mudaram:** `/api/categorias`, `/api/categorias/{id}` e `/api/lancamentos/{id}`. A rota `/api/PoupeApp` não existe.
- Os métodos ganharam nomes únicos no controller (`ListarCategorias`, `ObterCategoria`, `CriarCategoria`, `ObterLancamento`), e `[Tags]` mantém os grupos "Categorias" e "Lançamentos" separados no Swagger.
- Teste renomeado para `PoupeAppControllerTests` (70 testes no total).
- **Verificado no PostgreSQL:** as rotas respondem como antes (200, 201 com `Location: /api/categorias/{id}`, 400, 404, 405); o Swagger mostra os dois grupos; nenhum erro no log.

## Etapa 14: CRUD completo das 5 entidades (assíncrono) e corretor ortográfico

O dev pediu primeiro as chamadas síncronas e depois voltou atrás: **tudo ficou assíncrono**, do controller ao EF Core, com `CancellationToken` em todos os métodos.

**Application**
- `IRepository<T>`: base dos repositórios (`ObterPorIdAsync`, `ExisteAsync`, `Adicionar`, `Remover`); um repositório por entidade herda dela: `ICategoriaRepository`, `IMesReferenciaRepository`, `ILancamentoRepository`, `IParcelamentoRepository` e `IConfiguracaoRepository`.
- `Common/Validar.cs`: validações reutilizáveis (texto obrigatório com tamanho máximo, intervalo, não negativo), com mensagens no formato "O campo X é obrigatório.".
- Serviços e DTOs para as 5 entidades, nas pastas `Categorias/`, `Meses/`, `Lancamentos/`, `Parcelamentos/` e `Configuracoes/`. Todos estão registrados em `AddApplication()`.
- `CriarCategoriaRequest` foi renomeado para `SalvarCategoriaRequest`, usado no POST e no PUT.

**Regras implementadas**
- Categoria: nome único (sem diferenciar maiúsculas); não exclui categoria que tem lançamentos (409).
- Mês: ano 2000–2100, mês 1–12, único por ano+mês (409); sem `rendaBase` no request, copia a da configuração; excluir apaga os lançamentos.
- Lançamento: descrição obrigatória (até 150), valores não negativos, status Pago/Pendente, mês, categoria e parcelamento precisam existir (400); número da parcela dentro do total do parcelamento.
- Parcelamento: 1–600 parcelas; a primeira parcela sempre vira o dia 1 do mês; excluir solta o vínculo dos lançamentos.
- Configuração: renda não negativa; percentual de alerta entre 0,01 e 1.

**Infra:** `Repository<T>` (base) e os 5 repositórios, todos registrados em `AddInfra()`. O `AppDbContext` sobrescreve `SaveChanges(bool)` e `SaveChangesAsync(bool, ...)`, então a tradução de erros do banco vale para os dois.

**Web**
- `PoupeAppController` com 23 endpoints em 5 regiões, e `PoupeAppDependencias` com os 5 serviços.
- O JSON passou a aceitar e devolver enums como texto (`JsonStringEnumConverter`): `"status": "Pago"`.

**Testes:** `CategoriaServiceTests` cobre também atualizar e excluir; o novo `Web/CrudApiTests` cobre o CRUD das 5 entidades e as validações de lançamento. São **86 testes** no total.

**Verificado no PostgreSQL com os dados da planilha:**
- os totais de novembro batem (positivo 384,95, pendente 403,00);
- excluir a categoria 1 dá 409;
- num ciclo temporário de criar mês, parcelamento e lançamento, alterar o status, excluir o parcelamento (o lançamento ficou, sem vínculo) e excluir o mês (o lançamento foi junto), tudo funcionou e o banco voltou ao estado original;
- o Swagger mostra os 5 grupos.

**Corretor ortográfico (cSpell):**
- Os avisos "Unknown word" vinham da extensão *Code Spell Checker*, que estava conferindo só em inglês.
- Novo `cspell.json` na raiz: ativa o português (`en,pt-BR`), ignora pastas geradas e tem uma lista de palavras do projeto: formas sem acento usadas no código (`lancamento`, `configuracao`, `dependencias`...), termos técnicos (`npgsql`, `postgres`, `PGHOST`...) e nomes da planilha (`Nubank`, `Renner`...).
- Novo `.vscode/extensions.json`, que recomenda a extensão de português.
- Verificado no VS Code: os arquivos abertos ficaram sem nenhum aviso.

## Etapa 15: respostas documentadas no Swagger (`[ProducesResponseType]`)

Revisão a partir de uma análise de boas práticas feita sobre uma versão antiga do `CategoriasController`. Comparando com o código atual:

| Sugestão da análise | Situação |
|---|---|
| `AsNoTracking()` nas leituras | Já existia (nos repositórios) |
| `CancellationToken` | Já existia (nos 23 endpoints) |
| `ActionResult<T>` / `IReadOnlyList<T>` | Já existia |
| Barra em `[Route("api/[controller]")]` | Não se aplica: a rota atual é `[Route("api")]` e cada endpoint tem a rota completa |
| Remover `== null` depois do `ToListAsync` | Não se aplica: o código atual não tem essa checagem |
| **`[ProducesResponseType]`** | **Aplicado**: os 23 endpoints declaram o sucesso (200/201/204, com o tipo) e os erros (400/404/409 como `application/problem+json`); o 500 é declarado na classe |
| Injetar o `AppDbContext` no controller | **Não aplicado**: quebraria as camadas (a Web falaria direto com o banco, sem as validações dos serviços) |
| Lista vazia devolver 204 | **Não aplicado**: a API devolve 200 com `[]`. O cliente lê sempre o mesmo formato, e o próprio texto da análise aceita essa opção |

Verificado no OpenAPI gerado: todos os endpoints têm a resposta de sucesso com o tipo correto e os erros possíveis; 86 de 86 testes passando.

## Etapa 16: um controller por recurso, app integrado à API e CI

### Controllers: um por recurso (boa prática do ASP.NET)

O controller único (`PoupeAppController` + `record PoupeAppDependencias`) foi dividido em `CategoriasController`, `MesesController`, `LancamentosController`, `ParcelamentosController` e `ConfiguracaoController`. Todos herdam de `ApiControllerBase` (`[ApiController]`, o 500 documentado e a constante `Problema`) e recebem **só o seu serviço** pelo construtor primário. **As URLs não mudaram.** O registro do `record` saiu do `Program.cs`.

### Backend para o app
- `GET /api/lancamentos?ano=2026`: todos os lançamentos do ano numa chamada, para o app não fazer 12 requisições.
- **Regra da renda base** em `ConfiguracaoService`: mudar a renda da configuração atualiza o mês atual e os próximos que usam o valor antigo; meses passados e ajustados manualmente não mudam. O "hoje" vem de um `TimeProvider`, registrado em `AddApplication()`.
- **CORS** com as origens em `Cors:OrigensPermitidas` (`appsettings.Development.json`: Expo Web em `localhost:8081` e `localhost:19006`).
- Perfil de execução **`lan`** (`0.0.0.0:5211`), para o celular alcançar a API.

### App (Expo)
- Novo `src/api/` com `config`, `client` (`fetch`, tempo limite e erros `ProblemDetails`), `dtos`, `poupeApi` e `sincronizacao` (API ⇄ telas).
- `store.tsx`: a API virou a fonte dos dados. A tela atualiza na hora, a ação vai para a API numa fila e o app recarrega o estado oficial; se a API recusar, aparece um alerta e a mudança é desfeita. As telas não mudaram.
- `App.tsx`: tela "Sem conexão com a API" e aviso no topo quando a conexão cai.
- Ajustes: "Restaurar dados da planilha" virou "Recarregar dados do servidor".
- `@react-native-async-storage/async-storage` removido (sem uso). Novo `.env.example`.

### Regras decididas
1. **Status:** só "Pago" ou "Pendente"; o vazio virou Pendente (tipo `Status` e `seed.ts`).
2. **Renda base:** cada mês guarda a sua, com a regra acima. O app aplica a mesma regra na hora (`utils.aplicarNovaRendaBase`).

### CI
`.github/workflows/ci.yml`: em cada PR e push na `main`/`develop`, roda o build e os testes do backend (Release, avisos como erros) e o `npm ci`, a checagem de tipos e as versões do Expo no front. Detalhes em [09-ci.md](09-ci.md).

### Verificado
- Backend: 0 avisos, **95 de 95 testes**. Os 9 novos cobrem a listagem por ano, o CORS (origem permitida e negada) e a regra da renda com relógio fixo.
- O código real do app contra a API real e o PostgreSQL com os dados da planilha: **19 de 19 verificações** (detalhes em [08-integracao-app-api.md](08-integracao-app-api.md)). O banco voltou ao estado original.
- Front: typecheck, `expo install --check` e bundle Android sem erros.
- Os comandos do CI rodaram localmente com sucesso. O workflow em si só roda no GitHub, depois do push.

## Etapa 17: multiusuário com login e refinamentos da Application

### Multiusuário (cada usuário com os próprios dados)
- **ASP.NET Core Identity:** `Usuario` (Infra) e as rotas `/api/auth` (register, login, refresh, manage...). Mensagens de erro em português (`IdentityErrosPtBr`). Senha com 8+ caracteres, número, maiúscula e minúscula. O Swagger ganhou o botão **Authorize**.
- **Isolamento:**
  - `IPertenceAoUsuario` e `UsuarioId` nas 5 entidades;
  - filtro global por usuário no `AppDbContext`;
  - dono preenchido automaticamente ao salvar (e nunca alterado);
  - `[Authorize]` no `ApiControllerBase`;
  - índices únicos por usuário;
  - a busca por id do repositório base passou a usar uma consulta normal, que aplica o filtro.
- **Dados iniciais por usuário:** `DadosIniciaisService` (renda 0, alerta de 90% e 10 categorias) + `DadosIniciaisMiddleware`, com trava por usuário e escopo próprio. Os dados fixos da migration (configuração Id 1 e categorias) saíram.
- **Migration `MultiUsuario`:** cria as tabelas do Identity e o `UsuarioId` com chave estrangeira em cascata; a FK lançamento → categoria virou `NO ACTION`. **Apaga os dados antigos, que não tinham dono.**
- **Scripts de carga:** passaram a exigir o e-mail do usuário (`-Email` / 1º argumento) e só mexem nos dados dele. O `limpar-dados` volta o usuário ao estado de usuário novo.
- **App:** `LoginScreen`; `api/auth.ts`; `client.ts` com o `Bearer` e a renovação automática do token (`refreshToken`); sessão guardada com o `expo-secure-store` (no navegador, `localStorage`); botão Sair em Ajustes; o `PoupeApp.Web.http` mostra como usar o token.
- **Concorrência:** não implementada, por decisão. Com os dados por usuário, o ganho é mínimo; como ativar está documentado no doc 10.

### Refinamentos da Application
1. **`TimeProvider` nos parcelamentos:** os cálculos de parcelas lançadas, restantes, saldo e quitado recebem a data (`...Em(data)`). O `ParcelamentoService` usa o "hoje" injetado; o `DateTime.Today` saiu da entidade.
2. **Gerar lançamentos:** `POST /api/parcelamentos/{id}/lancamentos` cria uma parcela por mês (Pendente, na categoria "Parcelamentos" ou na informada), cria os meses que faltam e não duplica parcelas existentes. O app ganhou o botão "Gerar lançamentos nos meses" no parcelamento.
3. **Validações de parcela:** a mesma parcela de um parcelamento não pode ter dois lançamentos (409), e a parcela N precisa estar no mês certo (400, com a mensagem "cai em 01/2026, mas o lançamento está em 02/2026").
4. **Filtros e paginação:** `GET /api/lancamentos?ano=&categoriaId=&status=&pagina=&tamanhoPagina=` (página de até 500 itens), com o total no cabeçalho `X-Total-Count` (exposto no CORS).

### Verificado
- **127 testes** (eram 95): autenticação, isolamento entre usuários, dados iniciais (inclusive com chamadas em paralelo), geração de lançamentos, validações de parcela, filtros e paginação, e o "hoje" fixo nos parcelamentos. Build em Release com avisos tratados como erros: 0 avisos.
- **PostgreSQL real:**
  - migration aplicada;
  - cadastro e login, com senha fraca e login errado devolvendo mensagens em português;
  - 401 sem token;
  - carga da planilha para um usuário (PowerShell), e erro claro para um usuário inexistente (bash);
  - exclusão de um usuário apaga em cascata todos os dados dele, sem órfãos.
- **Código real do app contra a API real, com dois usuários:**
  - a Ana vê os 149 lançamentos, e o Bruno começa vazio, com as 10 categorias, e não acessa os dados da Ana (404);
  - a geração de lançamentos funcionou e não duplicou;
  - parcela repetida foi recusada;
  - filtros funcionaram;
  - token expirado foi renovado sozinho, e sessão sem renovação voltou ao login.
- **Bug encontrado e corrigido nessa verificação:** no primeiro acesso, as chamadas em paralelo do app criavam os dados iniciais ao mesmo tempo, e o banco recusava com 409. Ganhou um teste próprio.
- **Front:** typecheck, `expo install --check` e bundle Android sem erros. O app não foi aberto num celular ou emulador.

**Dado da planilha que as validações novas recusariam:** em novembro há um lançamento "Bifê + Ornamentação 2/2" ligado ao parcelamento, repetindo a parcela 2 de outubro, e a 2/2 cai em outubro. Ele continua no banco (a carga é por SQL), mas, se for editado pelo app, a API vai recusar até a parcela ser corrigida.

## Etapa 18: checklist do projeto

Novo [11-checklist.md](11-checklist.md), com tudo o que está pronto e o que falta, por área e com as prioridades. A principal pendência encontrada ao montá-lo: o app é fixo no ano de 2026 (`ANO = 2026` e os títulos das telas), e a API já aceita qualquer ano.

## Pontos que ficaram como estavam

- O código do front-end não foi alterado, exceto pela correção do `seed.ts`. O app continua salvando os dados no aparelho, sem usar a API.
