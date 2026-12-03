# 07: Tratamento global de erros

Toda falha da API, seja regra de negócio, erro do banco, JSON malformado, rota inexistente ou bug, chega ao cliente no **mesmo formato**: um `ProblemDetails` (RFC 9457), com `Content-Type: application/problem+json` e título em português.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Não encontrado",
  "status": 404,
  "detail": "Categoria 999 não encontrada.",
  "instance": "GET /api/categorias/999",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

| Campo | Para quê |
|---|---|
| `status` / `title` | O código HTTP e um título fixo por código, em português |
| `detail` | A mensagem para o usuário (a da exceção de negócio, ou uma genérica em erros inesperados) |
| `instance` | Qual requisição falhou (método + caminho) |
| `traceId` | Identificador da requisição (W3C trace id). Com logs estruturados ou OpenTelemetry, ele liga a resposta ao registro do erro no servidor. Peça esse valor a quem relatar um problema |
| `errors` | Só em erros de validação do ASP.NET (JSON malformado, campo com tipo errado) |
| `exception` | Só em **Development**, nos erros 500: tipo, mensagem e stack trace |

## Como funciona, camada por camada

```
Controller → Service (Application) → Repository / AppDbContext (Infra) → PostgreSQL
                    │                              │
                    │ lança ValidationException,   │ erro do banco (unicidade, FK, CHECK...)
                    │ NotFoundException ou         │ é traduzido em ConflictException/ValidationException
                    │ ConflictException            │ (ErrosDoBanco)
                    ▼                              ▼
              GlobalExceptionHandler (Web): converte em ProblemDetails + registra no log
```

| Camada | Arquivo | Papel |
|---|---|---|
| Application | `Common/Exceptions/*.cs` | As 3 exceções de negócio. Aceitam a exceção original (`innerException`), para não perder a causa |
| Infra | `Persistence/ErrosDoBanco.cs` | Traduz os erros do PostgreSQL em exceções da Application |
| Infra | `Persistence/AppDbContext.cs` | `SaveChangesAsync` usa o `ErrosDoBanco`. Assim, a Web não precisa conhecer o banco |
| Web | `ErrorHandling/GlobalExceptionHandler.cs` | Captura **qualquer** exceção, escolhe o status, registra no log e escreve o ProblemDetails |
| Web | `ErrorHandling/TratamentoDeErros.cs` | `AddTratamentoDeErros()` (títulos, `instance`, registro do handler) e `UseTratamentoDeErros()` (primeiro middleware + `UseStatusCodePages`) |

## Mapa de erros

| Origem | Status | `detail` |
|---|---|---|
| `ValidationException` | 400 Dados inválidos | Mensagem da exceção |
| `NotFoundException` | 404 Não encontrado | Mensagem da exceção |
| `ConflictException` | 409 Conflito | Mensagem da exceção |
| JSON malformado ou tipo errado (model binding) | 400 Dados inválidos | Lista em `errors` |
| `BadHttpRequestException` (requisição malformada, corpo grande demais...) | O status dela (400, 413...) | "A requisição é inválida ou está malformada." |
| Sem login ou token inválido | 401 Não autenticado | (vazio). No login com senha errada: "E-mail ou senha inválidos." |
| Rota inexistente | 404 Não encontrado | (vazio) |
| Método não permitido (ex.: `DELETE /api/categorias`) | 405 Método não permitido | (vazio) |
| Cliente cancelou a requisição | 499, sem corpo | Registrado só como informação, não como erro |
| **Qualquer outra exceção** | 500 Erro interno do servidor | "Ocorreu um erro inesperado. Tente novamente mais tarde." |

### Erros do PostgreSQL (traduzidos na Infra)

| Erro no banco | Vira | Status |
|---|---|---|
| Unicidade (`23505`) | `ConflictException` "Já existe um registro com esses dados." | 409 |
| Chave estrangeira (`23503`), ex.: apagar uma categoria que tem lançamentos | `ConflictException` "O registro está vinculado a outros dados..." | 409 |
| Concorrência (`DbUpdateConcurrencyException`) | `ConflictException` "O registro foi alterado ou removido por outra operação..." | 409 |
| `CHECK` (`23514`), ex.: mês 13 | `ValidationException` "Um dos valores está fora do intervalo permitido." | 400 |
| `NOT NULL` (`23502`) | `ValidationException` "Um campo obrigatório não foi preenchido." | 400 |
| Texto maior que a coluna (`22001`) | `ValidationException` "Um dos textos é maior do que o permitido." | 400 |
| Qualquer outro erro do banco | não é traduzido | 500 |

> Os serviços continuam validando antes de salvar (por exemplo, o nome duplicado de categoria). A tradução da Infra é uma **segunda proteção**, para casos que escapam dessa validação, como duas requisições criando a mesma categoria ao mesmo tempo.

## Log

| Situação | Nível | O que é registrado |
|---|---|---|
| 4xx (erro esperado) | `Warning` | Status, método, caminho e mensagem, mais a causa original quando ela existe (ex.: o erro do PostgreSQL) |
| 5xx (erro inesperado) | `Error` | A exceção completa, com stack trace |
| Cliente cancelou | `Information` | Método e caminho |

## Segurança

Em **Production**, uma resposta 500 nunca mostra a mensagem, o tipo ou o stack trace da exceção; eles ficam só no log. Em **Development**, o campo `exception` mostra esses dados, para facilitar a depuração.

## Como usar em código novo

- **Nos serviços (Application),** lance a exceção que representa o problema, com uma mensagem clara para o usuário:
  ```csharp
  var mes = await repository.ObterAsync(ano, mes, ct)
      ?? throw new NotFoundException($"Mês {mes}/{ano} não encontrado.");
  ```
- **Nos controllers,** **não** use `try/catch` nem devolva `NotFound()`/`BadRequest()` para erros de negócio. Deixe a exceção subir: o tratamento global responde.
- **Para um erro novo,** escolha uma das 3 exceções. Se nenhuma servir, crie outra em `Application/Common/Exceptions` e inclua-a no `switch` do `GlobalExceptionHandler`. Se o status for novo, inclua também o título dele em `TratamentoDeErros.Titulos`.

## Testes

| Arquivo | O que cobre |
|---|---|
| `tests/PoupeApp.Tests/Web/TratamentoDeErrosTests.cs` | A API real em memória (`WebApplicationFactory`): 400, 404, 409, JSON malformado, rota inexistente, 405, 500 em Production (sem vazar detalhes) e em Development (com detalhes), cliente que pede HTML e requisição válida que não é afetada |
| `tests/PoupeApp.Tests/Infra/ErrosDoBancoTests.cs` | A tradução de cada código de erro do PostgreSQL, a concorrência e os erros que não devem ser traduzidos |
| `tests/PoupeApp.Tests/Web/ApiFactory.cs` | Fábrica que sobe a API com banco em memória, pronta para outros testes de integração |
