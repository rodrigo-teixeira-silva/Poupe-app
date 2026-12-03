# 04: Guia de continuidade

## Receita: adicionar uma funcionalidade (exemplo: Lançamentos)

Siga o mesmo padrão de **Categorias**, que é a implementação de referência. Os arquivos ficam assim:

| # | Camada | Arquivo | O que fazer |
|---|---|---|---|
| 1 | Domain | `Entities/Lancamento.cs` | Já existe. Coloque aqui as regras de negócio que só dependem da própria entidade |
| 2 | Application | `Common/Interfaces/ILancamentoRepository.cs` | Declare só as consultas e gravações de que o caso de uso precisa (por exemplo, `ListarPorMesAsync(ano, mes)`, `Adicionar`, `Remover`) |
| 3 | Application | `Lancamentos/LancamentoDtos.cs` | Records de entrada e saída (`LancamentoDto`, `CriarLancamentoRequest`). Nunca devolva a entidade diretamente pela API |
| 4 | Application | `Lancamentos/ILancamentoService.cs` + `LancamentoService.cs` | Validações e regras. Lance `ValidationException`, `NotFoundException` ou `ConflictException`. Termine com `unitOfWork.SaveChangesAsync()` |
| 5 | Application | `DependencyInjection.cs` | `services.AddScoped<ILancamentoService, LancamentoService>();` |
| 6 | Infra | `Persistence/Repositories/LancamentoRepository.cs` | Implemente a interface com o `AppDbContext`. Use `Include()` quando precisar dos totais calculados |
| 7 | Infra | `DependencyInjection.cs` | `services.AddScoped<ILancamentoRepository, LancamentoRepository>();` |
| 8 | Web | `Controllers/LancamentosController.cs` | Controller fino: recebe a requisição, chama o serviço e devolve o resultado. Não coloque regra de negócio aqui |
| 9 | Tests | `tests/PoupeApp.Tests/Application/LancamentoServiceTests.cs` | Copie o padrão de `CategoriaServiceTests` (banco em memória já com os seeds) |
| 10 | Infra | migration | Só se o modelo mudou: `dotnet ef migrations add ...` (ver [03-como-rodar.md](03-como-rodar.md)) |

### Regras para manter a arquitetura limpa

- **Domain** não referencia nenhum outro projeto nem pacote. Nada de EF Core nem atributos de banco.
- **Application** não conhece EF Core nem Npgsql. Acessa dados só pelas interfaces em `Common/Interfaces`.
- **Mapeamento de banco** (tamanho, tipo, índice, relacionamento, seed, `Ignore`) fica só em `Infra/Persistence/Configurations`, um arquivo por entidade.
- Toda propriedade **calculada** nova em uma entidade precisa de `builder.Ignore(...)` na configuração dela. O teste `PostgresModelTests.PropriedadesCalculadas_NaoViramColunas` ajuda a pegar esquecimentos.
- **Controllers** só fazem a ponte entre HTTP e o serviço. O tratamento de erro é global (`ApplicationExceptionHandler`).

## Próximos passos sugeridos

**Para começar a usar o banco**
1. Subir o PostgreSQL (`docker compose up -d --build`, que usa `docker/postgres/Dockerfile`, ou uma instalação local).
2. Aplicar a migration `CriacaoInicial`, que já existe: `dotnet ef database update ...` (comandos em [03-como-rodar.md](03-como-rodar.md)).
3. Testar `GET /api/categorias`, que deve devolver as 10 categorias do seed.

**Funcionalidades que faltam (o modelo já existe)**
- **Meses** (`MesReferencia`): criar um mês copiando `RendaBase` da `Configuracao`; consultar o mês com os totais (TotalRenda, TotalGastos, Positivo, Pendente, PercentualGasto); alertar quando `PercentualGasto` passar de `Configuracao.PercentualAlerta`.
- **Lançamentos**: CRUD por mês e marcação de Pago/Pendente.
- **Parcelamentos**: CRUD e geração automática dos lançamentos de cada parcela nos meses correspondentes; resumo com saldo restante e parcelas quitadas.
- **Configuração**: consultar e alterar a renda base e o percentual de alerta (registro único, Id 1).
- **Categorias**: completar com editar e excluir. Ao excluir, tratar a FK `Restrict`: uma categoria com lançamentos não pode ser apagada, o que deveria virar um 409.

**Melhorias técnicas**
- **Renda base por mês no app:** hoje o front calcula todos os meses com a `rendaBase` atual; o backend guarda a renda de cada mês para preservar o histórico. Alinhar isso ao integrar.
- **Atualizar o Expo** (SDK 54 → 58) para eliminar as 9 vulnerabilidades restantes das ferramentas de build; é uma mudança grande, e as telas precisam ser testadas depois.
- **Conectar o app à API:** hoje o `poupe-app-Front-end` guarda tudo no aparelho (AsyncStorage, `src/store.tsx`). Para usar o backend, é preciso configurar CORS no `Program.cs`, criar os endpoints que faltam e trocar o `store` por chamadas HTTP. As fórmulas de `src/utils.ts` já existem no Domain (`MesReferencia`, `Parcelamento`).
- Tirar a senha do `appsettings.json` e passar a usar *user secrets* ou variáveis de ambiente.
- Testes de integração da API com `WebApplicationFactory` (e, se quiser, Testcontainers para um PostgreSQL real).
