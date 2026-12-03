# 04: Guia de continuidade

## Receita: adicionar uma funcionalidade

As 5 entidades (Categorias, Meses, Lançamentos, Parcelamentos e Configuração) já têm CRUD completo, **tudo assíncrono** (`async`/`await` com `CancellationToken` do controller até o EF Core). Use qualquer uma como modelo; a tabela usa Lançamentos como exemplo.

Siga o mesmo padrão de **Categorias**, que é a implementação de referência. Os arquivos ficam assim:

| # | Camada | Arquivo | O que fazer |
|---|---|---|---|
| 1 | Domain | `Entities/Lancamento.cs` | Já existe. Coloque aqui as regras de negócio que só dependem da própria entidade |
| 2 | Application | `Common/Interfaces/ILancamentoRepository.cs` | Herde de `IRepository<T>` (que já tem `ObterPorIdAsync`, `ExisteAsync`, `Adicionar` e `Remover`) e declare só as consultas extras (ex.: `ListarPorMesAsync`) |
| 3 | Application | `Lancamentos/LancamentoDtos.cs` | Records de entrada e saída (`LancamentoDto`, `SalvarLancamentoRequest`). Nunca devolva a entidade diretamente pela API |
| 4 | Application | `Lancamentos/ILancamentoService.cs` + `LancamentoService.cs` | Métodos `async` com `CancellationToken`. Valide com `Validar.Texto/Intervalo/NaoNegativo` e lance `ValidationException`, `NotFoundException` ou `ConflictException`. Termine com `await unitOfWork.SaveChangesAsync(cancellationToken)` |
| 5 | Application | `DependencyInjection.cs` | `services.AddScoped<ILancamentoService, LancamentoService>();` |
| 6 | Infra | `Persistence/Repositories/LancamentoRepository.cs` | Herde de `Repository<T>` e implemente as consultas extras com os métodos async do EF Core (`ToListAsync`, `FirstOrDefaultAsync`, `AnyAsync`). Use `AsNoTracking()` em leituras e `Include()` quando o DTO precisar dos relacionamentos |
| 7 | Infra | `DependencyInjection.cs` | `services.AddScoped<ILancamentoRepository, LancamentoRepository>();` |
| 8 | Web | `Controllers/LancamentosController.cs` | Um controller por recurso, herdando de `ApiControllerBase` e recebendo só o serviço (ver abaixo). Endpoints finos: recebem a requisição, chamam o serviço e devolvem o resultado |
| 9 | Tests | `tests/PoupeApp.Tests/` | Serviço: copie `Application/CategoriaServiceTests` (banco em memória com os seeds). API: copie `Web/CrudApiTests` (API real em memória) |
| 10 | Infra | migration | Só se o modelo mudou: `dotnet ef migrations add ...` (ver [03-como-rodar.md](03-como-rodar.md)) |

### Controllers: um por recurso

A API tem **um controller por recurso**, que é o padrão do ASP.NET Core. Cada um recebe **só o seu serviço** pelo construtor primário:

| Controller | Rota base | Serviço |
|---|---|---|
| `CategoriasController` | `api/categorias` | `ICategoriaService` |
| `MesesController` | `api/meses` | `IMesReferenciaService` |
| `LancamentosController` | `api/lancamentos` (+ `api/meses/{mesId}/lancamentos`) | `ILancamentoService` |
| `ParcelamentosController` | `api/parcelamentos` | `IParcelamentoService` |
| `ConfiguracaoController` | `api/configuracao` | `IConfiguracaoService` |

O que é comum a todos fica na classe base `ApiControllerBase`: `[ApiController]`, o 500 documentado no Swagger e a constante `Problema` (`application/problem+json`).

```csharp
namespace PoupeApp.Web.Controllers;

[Route("api/meses")]
[Tags("Meses")]
public class MesesController(IMesReferenciaService service) : ApiControllerBase
{
    [HttpGet("{id:int}")]
    [ProducesResponseType<MesReferenciaDto>(StatusCodes.Status200OK)]                  // sucesso, com o tipo
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, Problema)]  // cada erro possível
    public async Task<ActionResult<MesReferenciaDto>> Obter(int id, CancellationToken cancellationToken) =>
        Ok(await service.ObterPorIdAsync(id, cancellationToken));
}
```

**Para criar um recurso novo:**
1. Crie `Controllers/<Recurso>Controller.cs`, herdando de `ApiControllerBase`, com `[Route("api/<recurso>")]` (minúsculas, no plural) e `[Tags("<Nome>")]`.
2. Receba **só o serviço** do recurso no construtor primário. Não há registro extra no `Program.cs`: o ASP.NET cria os controllers sozinho, e basta o serviço estar registrado em `AddApplication()`.
3. Em cada endpoint, declare os `[ProducesResponseType]`. O **200 precisa ser declarado**: como a classe base já documenta o 500, o ASP.NET não deduz mais o 200 do `ActionResult<T>`. Em POST, use 201 com `CreatedAtAction(nameof(Obter), ...)`; em DELETE, `[ProducesResponseType(StatusCodes.Status204NoContent)]`.
4. Para uma rota aninhada em outro recurso, use `~/` para ignorar o prefixo do controller, como em `[HttpGet("~/api/meses/{mesId:int}/lancamentos")]`.

> **Por que não um controller único?** Essa foi a primeira versão (`PoupeAppController`, Etapas 13 a 15), descartada na Etapa 16. Com um arquivo só, cada funcionalidade nova aumentava o mesmo arquivo e gerava conflitos de merge; toda requisição criava os 5 serviços; e um serviço não registrado derrubava todas as rotas da API.

### Entidade nova: pertence a um usuário

Toda entidade de dados do usuário deve:
1. implementar `IPertenceAoUsuario` (Domain), com `public string UsuarioId { get; set; } = string.Empty;`;
2. ter, na configuração da Infra, o `UsuarioId` obrigatório e a chave estrangeira para `Usuario` com `OnDelete(Cascade)` (copie de `CategoriaConfiguration`);
3. ganhar o filtro global no `AppDbContext.OnModelCreating`: `modelBuilder.Entity<X>().HasQueryFilter(e => e.UsuarioId == UsuarioAtualId);`;
4. ter os índices únicos **começando pelo `UsuarioId`**.

O `UsuarioId` é preenchido sozinho ao salvar: os serviços não precisam lidar com ele.

### Regras para manter a arquitetura limpa

- **Domain** não referencia nenhum outro projeto nem pacote. Nada de EF Core nem atributos de banco.
- **Application** não conhece EF Core nem Npgsql. Acessa dados só pelas interfaces em `Common/Interfaces`.
- **Mapeamento de banco** (tamanho, tipo, índice, relacionamento, seed, `Ignore`) fica só em `Infra/Persistence/Configurations`, um arquivo por entidade.
- Toda propriedade **calculada** nova em uma entidade precisa de `builder.Ignore(...)` na configuração dela. O teste `PostgresModelTests.PropriedadesCalculadas_NaoViramColunas` ajuda a pegar esquecimentos.
- **Controllers** só fazem a ponte entre HTTP e o serviço. O tratamento de erro é global (`GlobalExceptionHandler`): lance a exceção no serviço e não use `try/catch` no controller. Veja [07-tratamento-de-erros.md](07-tratamento-de-erros.md).

## Próximos passos sugeridos

**Para começar a usar o banco**
1. Subir o PostgreSQL (`docker compose up -d --build`, que usa `docker/postgres/Dockerfile`, ou uma instalação local).
2. Aplicar a migration `CriacaoInicial`, que já existe: `dotnet ef database update ...` (comandos em [03-como-rodar.md](03-como-rodar.md)).
3. Criar uma conta (no app ou em `POST /api/auth/register`), fazer login e testar `GET /api/categorias` com o token: devolve as 10 categorias padrão do usuário.

**O que já existe (base para o dev refinar)**
- CRUD das 5 entidades, com validações, 404/409 e totais do mês. As regras atuais são um ponto de partida; ajuste mensagens, limites e o que cada endpoint devolve.

**Ideias para evoluir**
- **Meses:** alerta quando `PercentualGasto` passar de `Configuracao.PercentualAlerta` (o dado já existe nos dois lados).
- **Parcelamentos:** gerar automaticamente os lançamentos de cada parcela nos meses correspondentes.
- **Lançamentos:** filtros (por categoria, por status) e paginação, se as listas crescerem.
- **Resumo do ano:** um endpoint com os totais dos 12 meses (equivalente à tela Resumo do app).

**Melhorias técnicas**
- **Atualizar o Expo** (SDK 54 → 58) para eliminar as 9 vulnerabilidades restantes das ferramentas de build; é uma mudança grande, e as telas precisam ser testadas depois.
- **Proteger a `main` no GitHub**, exigindo os checks do CI antes do merge (passo a passo em [09-ci.md](09-ci.md)).
- **Segurança antes de publicar:** HTTPS obrigatório, limite de tentativas de login, envio de e-mail (confirmação e "esqueci a senha") e chaves do Data Protection persistidas (ver [10-usuarios-e-login.md](10-usuarios-e-login.md)).
- **App offline:** hoje, sem API, o app mostra a tela "Sem conexão". Guardar uma cópia local para leitura offline seria uma evolução.
- Tirar a senha do `appsettings.json` e passar a usar *user secrets* ou variáveis de ambiente.
- Testcontainers, para os testes de integração rodarem num PostgreSQL real (hoje usam banco em memória).
