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

## Pontos que ficaram como estavam

- O front-end (`pupe-app-Front-end`) não foi alterado.
