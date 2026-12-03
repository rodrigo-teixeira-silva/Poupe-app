# 01: Arquitetura do backend

O backend (`poupe-app-back`) segue **Clean Architecture** em quatro camadas. Cada camada é um projeto .NET 10 separado, reunido na solução `PoupeApp.slnx`.

## Camadas e dependências

```
        ┌──────────────────────┐
        │   PoupeApp.Web       │  API HTTP: controllers, Program.cs, appsettings
        └──────┬────────┬──────┘
               │        │
               ▼        ▼
┌──────────────────┐  ┌──────────────────┐
│ PoupeApp.Infra   │─▶│ PoupeApp.        │  Casos de uso, DTOs, interfaces
│ EF Core +        │  │ Application      │  (contratos que a Infra implementa)
│ PostgreSQL       │  └────────┬─────────┘
└──────────────────┘           │
                               ▼
                    ┌──────────────────┐
                    │ PoupeApp.Domain  │  Entidades e regras de negócio puras
                    └──────────────────┘
```

A seta significa "referencia". A regra é: **as dependências sempre apontam para dentro**, em direção ao Domain.

| Projeto | Referencia | Pacotes externos | Responsabilidade |
|---|---|---|---|
| `PoupeApp.Domain` | nada | nenhum | Entidades (`Categoria`, `Lancamento`, ...), enum `StatusLancamento` e cálculos (Positivo, SaldoRestante, ...). Não sabe que existe banco, HTTP ou EF Core. |
| `PoupeApp.Application` | Domain | `Microsoft.Extensions.DependencyInjection.Abstractions` | Casos de uso (`CategoriaService`), DTOs, interfaces de repositório (`ICategoriaRepository`, `IUnitOfWork`) e exceções de negócio. Não sabe qual banco é usado. |
| `PoupeApp.Infra` | Application (e, por tabela, Domain) | `Npgsql.EntityFrameworkCore.PostgreSQL` | `AppDbContext`, mapeamento das tabelas (`Configurations/`), seeds, repositórios e, futuramente, as **migrations**. |
| `PoupeApp.Web` | Application, Infra | `AspNetCore.OpenApi`, `Swashbuckle.SwaggerUI`, `EntityFrameworkCore.Design` | Projeto de inicialização: `Program.cs`, controllers, tratamento de erros e configuração. |
| `PoupeApp.Tests` | Domain, Application, Infra | `xunit.v3`, `EntityFrameworkCore.InMemory`, `Testing.Extensions.CodeCoverage` | Testes automatizados de todas as camadas, menos a Web. |

Uma configuração comum a todos os projetos (`net10.0`, `Nullable`, `ImplicitUsings`) fica em `Directory.Build.props`, na raiz do backend.

**Versões dos pacotes:** ficam todas em `Directory.Packages.props` (*Central Package Management*), fixadas sem curinga. Os `.csproj` só dizem **qual** pacote usam, sem versão. Para adicionar um pacote, inclua um `<PackageVersion>` no `Directory.Packages.props` e um `<PackageReference Include="..." />` (sem `Version`) no `.csproj`; o `dotnet add package` já faz isso sozinho.

## Árvore de pastas

```
poupe-app-back/
├── PoupeApp.slnx                  Solução com os 5 projetos
├── Directory.Build.props          Configuração compartilhada (TargetFramework etc.)
├── Directory.Packages.props       Versões de TODOS os pacotes NuGet (fixas)
├── global.json                    Fixa o SDK .NET 10 e ativa o Microsoft.Testing.Platform
├── dotnet-tools.json              Ferramentas locais: csharpier e dotnet-ef
├── docker-compose.yml             Sobe o PostgreSQL usando a imagem de docker/postgres
├── docker/postgres/Dockerfile     Imagem PostgreSQL 17 (alpine) do projeto
├── scripts/seed/                  Popular/limpar o banco de desenvolvimento (ver 06-popular-banco.md)
├── launch.json                    Configuração de debug (VS Code) → PoupeApp.Web
├── src/
│   ├── PoupeApp.Domain/
│   │   ├── Entities/              Categoria, Configuracao, Lancamento, MesReferencia, Parcelamento
│   │   └── Enums/                 StatusLancamento (Pendente, Pago)
│   ├── PoupeApp.Application/
│   │   ├── Categorias/            Serviço, interface e DTOs de cada funcionalidade
│   │   ├── Meses/                 (mesma estrutura nas 5 pastas)
│   │   ├── Lancamentos/
│   │   ├── Parcelamentos/
│   │   ├── Configuracoes/
│   │   ├── Common/Exceptions/     NotFound (404), Conflict (409), Validation (400)
│   │   ├── Common/Interfaces/     IRepository<T> (base), um repositório por entidade, IUnitOfWork
│   │   ├── Common/Validar.cs      Validações de entrada (texto, intervalo, não negativo)
│   │   └── DependencyInjection.cs services.AddApplication()
│   ├── PoupeApp.Infra/
│   │   ├── Persistence/
│   │   │   ├── AppDbContext.cs    DbContext (também é o IUnitOfWork)
│   │   │   ├── Configurations/    Um IEntityTypeConfiguration<T> por entidade (+ seeds)
│   │   │   ├── Repositories/      Repository<T> (base) + um repositório por entidade
│   │   │   └── Migrations/        CriacaoInicial + AppDbContextModelSnapshot
│   │   └── DependencyInjection.cs services.AddInfra(configuration)
│   └── PoupeApp.Web/
│       ├── Controllers/           Um controller por recurso + ApiControllerBase (base comum)
│       ├── ErrorHandling/         Tratamento global de erros (GlobalExceptionHandler, TratamentoDeErros)
│       ├── Properties/            launchSettings.json (http :5211, https :7105)
│       ├── Program.cs
│       ├── appsettings*.json      Connection string "DefaultConnection"
│       └── PoupeApp.Web.http      Requisições de exemplo
└── tests/
    └── PoupeApp.Tests/
        ├── Domain/                Cálculos das entidades
        ├── Application/           CategoriaService (validações, conflitos, 404)
        ├── Infra/                 Seeds, relacionamentos, SQL gerado e tradução de erros do banco
        └── Web/                   API em memória (WebApplicationFactory): tratamento global de erros
```

## Como uma requisição percorre as camadas

`POST /api/categorias  { "nome": "Lazer" }`

1. **Web**: `CategoriasController.Criar` recebe o JSON e chama `ICategoriaService.CriarAsync`.
2. **Application**: `CategoriaService` valida o nome (obrigatório, até 100 caracteres, sem repetir), cria a entidade `Categoria` e chama `ICategoriaRepository.Adicionar` e `IUnitOfWork.SaveChangesAsync`.
3. **Infra**: `CategoriaRepository` e `AppDbContext` gravam no PostgreSQL.
4. **Web**: devolve `201 Created` com o `CategoriaDto`. Se qualquer camada lançar uma exceção, o tratamento global (`GlobalExceptionHandler`) a converte em uma resposta `ProblemDetails`. Os detalhes estão em [07-tratamento-de-erros.md](07-tratamento-de-erros.md):

| Exceção (Application) | HTTP |
|---|---|
| `ValidationException` | 400 Bad Request |
| `NotFoundException` | 404 Not Found |
| `ConflictException` | 409 Conflict |
| erro do PostgreSQL (unicidade, FK, CHECK...) | traduzido na Infra para 409/400 |
| qualquer outra | 500, com mensagem genérica (sem detalhes técnicos em produção) |

## Usuários (multiusuário)

Todas as tabelas de dados têm a coluna **`UsuarioId`**, que referencia `AspNetUsers`, a tabela de usuários do ASP.NET Core Identity. Cada usuário só vê e altera os próprios registros: o `AppDbContext` aplica um filtro global em todas as consultas e preenche o dono dos registros novos. Detalhes em [10-usuarios-e-login.md](10-usuarios-e-login.md).

## Modelo de dados

O modelo é o mesmo do código original. Ele vem da planilha de controle financeiro: cada aba mensal é um `MesReferencia`, cada linha é um `Lancamento`, e a aba "Parcelas" é `Parcelamento`.

```
Configuracao (1 registro)        Categoria ──┐ 1..N (Restrict: não apaga com lançamentos)
                                             ▼
MesReferencia ─── 1..N (Cascade) ──▶ Lancamento ◀── N..1 (SetNull) ─── Parcelamento
 (único por Ano+Mes)                  Status = "Pendente" | "Pago" (texto)
```

| Tabela | Colunas principais | Regras no banco |
|---|---|---|
| `Configuracoes` | RendaMensalBase numeric(18,2), PercentualAlerta numeric(5,4) | Uma por usuário (índice único em UsuarioId), criada no primeiro acesso |
| `Categorias` | Nome varchar(100) | Nome único **por usuário**; cada usuário começa com 10 categorias padrão |
| `MesesReferencia` | Ano, Mes, RendaBase, RendaExtra, ValoresAParte | Índice único (UsuarioId, Ano, Mes); CHECK Ano 2000..2100 e Mes 1..12 |
| `Parcelamentos` | Descricao varchar(150), ValorParcela, NumeroParcelas, PrimeiraParcela `date` | CHECK NumeroParcelas 1..600 |
| `Lancamentos` | Descricao varchar(150), Valor, ValorAlternativo, Status varchar(20), NumeroParcela | FKs para Categoria, MesReferencia e Parcelamento |

**Propriedades calculadas** (não viram colunas, estão marcadas com `Ignore` na Infra):
- `MesReferencia`: `TotalRenda`, `TotalGastos`, `Positivo`, `Pendente`, `PercentualGasto`. Os lançamentos precisam estar carregados com `Include()`.
- `Parcelamento`: `ValorTotal`, `UltimaParcela`, `ParcelasLancadas`, `ParcelasRestantes`, `SaldoRestante`, `Quitado`, e o método `ParcelasLancadasEm(data)`.
- `Lancamento`: `ParcelaTexto` (por exemplo, "3/10").
