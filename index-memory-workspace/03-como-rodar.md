# 03: Como rodar o backend

Todos os comandos abaixo são executados em `Poupe-app/poupe-app-back`.

## Pré-requisitos

- **.NET SDK 10** (o `global.json` exige 10.0.100 ou mais novo).
- **PostgreSQL** acessível em `localhost:5432`, de uma destas formas:
  - com Docker Compose: `docker compose up -d --build` (monta a imagem de `docker/postgres/Dockerfile`);
  - com Docker, mas sem Compose:
    ```bash
    docker build -t poupe-postgres docker/postgres
    docker run -d --name poupe-postgres -p 5432:5432 -v poupe-pgdata:/var/lib/postgresql/data poupe-postgres
    ```
  - ou com o PostgreSQL instalado no Windows, usando o usuário `postgres`, a senha `postgres` e o banco `poupe-app`.

  A imagem já vem com o banco `poupe-app` e o usuário e a senha `postgres`, que são os valores do `appsettings.json`. Para trocar a senha, use `-e POSTGRES_PASSWORD=...` no `docker run` e atualize a connection string. Para saber se o banco já está pronto, rode `docker ps`: a coluna STATUS mostra `(healthy)`.

  > As variáveis `POSTGRES_*` só são lidas na **primeira** inicialização do volume. Se mudar a senha depois, rode `docker compose down -v` para recriar o banco (isso apaga os dados).

  Todos os comandos do Docker (logs, psql, backup, problemas comuns) estão em [05-docker.md](05-docker.md).
- As ferramentas locais (`dotnet-ef`, `csharpier`): `dotnet tool restore`.

A connection string fica em `src/PoupeApp.Web/appsettings.json`:

```json
"DefaultConnection": "Host=localhost;Port=5432;Database=poupe-app;Username=postgres;Password=postgres"
```

> Para não versionar uma senha real, use *user secrets* no projeto Web:
> `dotnet user-secrets init --project src/PoupeApp.Web` e
> `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=...;Password=..." --project src/PoupeApp.Web`

## Build e testes

```bash
dotnet build PoupeApp.slnx
dotnet test PoupeApp.slnx
```

Os testes usam o **xUnit v3** sobre o *Microsoft.Testing.Platform*, ativado no `global.json`. Outras formas úteis:

```bash
# Rodar só uma classe ou um teste (filtro do xUnit v3)
dotnet test PoupeApp.slnx -- --filter-class "*CategoriaServiceTests"
dotnet test PoupeApp.slnx -- --filter-method "*Criar_NomeDuplicado*"

# Gerar a cobertura de código (o relatório .cobertura.xml vai para TestResults/, que o git ignora)
dotnet test PoupeApp.slnx --coverage --coverage-output-format cobertura
```

Os testes **não precisam** de PostgreSQL: usam um banco em memória e geram o SQL do Npgsql sem abrir conexão.

## Migrations (EF Core)

As migrations ficam na **Infra**, e a **Web** é o projeto de inicialização, onde estão a configuração e a connection string. Por isso todo comando usa `--project` e `--startup-project`:

```bash
# Aplicar no banco (a migration CriacaoInicial já existe: cria as tabelas e os seeds, Configuração + 10 categorias)
dotnet ef database update --project src/PoupeApp.Infra --startup-project src/PoupeApp.Web

# Desfazer a última migration ainda não aplicada
dotnet ef migrations remove --project src/PoupeApp.Infra --startup-project src/PoupeApp.Web

# Gerar o script SQL (para revisar ou rodar manualmente)
dotnet ef migrations script --project src/PoupeApp.Infra --startup-project src/PoupeApp.Web -o migration.sql

# Criar uma nova migration depois de alterar o modelo
dotnet ef migrations add NomeDescritivo --project src/PoupeApp.Infra --startup-project src/PoupeApp.Web
```

A pasta `Persistence/Migrations` já existe, então o EF grava as novas migrations nela automaticamente, sem precisar de `--output-dir`.

Para popular o banco com os dados da planilha (12 meses, 149 lançamentos e 6 parcelamentos), veja [06-popular-banco.md](06-popular-banco.md):
`./scripts/seed/popular-banco.sh voce@exemplo.com` (Linux/macOS) ou `.\scripts\seed\popular-banco.ps1 -Email voce@exemplo.com` (Windows). O usuário precisa estar cadastrado antes.

> ⚠️ A migration **`MultiUsuario`** apaga os dados existentes, que não têm dono (ver [10-usuarios-e-login.md](10-usuarios-e-login.md)). Depois de aplicá-la, crie sua conta e recarregue a planilha com o script de carga.

Fluxo de trabalho: altere uma entidade (Domain) ou o mapeamento dela (Infra/Configurations), rode `migrations add NomeDescritivo`, revise o arquivo gerado e rode `database update`.

## Rodar a API

```bash
dotnet run --project src/PoupeApp.Web --launch-profile http
```

| URL | O que é |
|---|---|
| http://localhost:5211/ | Redireciona para o Swagger |
| http://localhost:5211/swagger | Swagger UI (só em Development) |
| http://localhost:5211/openapi/v1.json | Documento OpenAPI |
| http://localhost:5211/api/categorias | Lista as categorias |

Com o perfil `https`, a API também responde em `https://localhost:7105`. Com o perfil `lan` (`--launch-profile lan`), ela escuta em `0.0.0.0:5211` e aceita conexões de outros aparelhos da rede, como o celular com o app. Detalhes em [08-integracao-app-api.md](08-integracao-app-api.md). No VS Code, a configuração de debug "PoupeApp.Web (https)" do `launch.json` já aponta para o projeto certo. O arquivo `src/PoupeApp.Web/PoupeApp.Web.http` traz requisições prontas.

## Problemas comuns

| Sintoma | Causa provável |
|---|---|
| `GET /api/categorias` devolve 500 e o log diz "Failed to connect to 127.0.0.1:5432" | O PostgreSQL não está rodando |
| 500 com `relation "Categorias" does not exist` | A migration ainda não foi aplicada: rode `dotnet ef database update ...` |
| `dotnet ef` não é reconhecido | Rode `dotnet tool restore` |
| "Unable to create a 'DbContext'" no `dotnet ef` | Faltou `--startup-project src/PoupeApp.Web` |
