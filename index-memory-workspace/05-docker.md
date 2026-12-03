# 05: Docker (PostgreSQL)

Comandos para subir e administrar o banco PostgreSQL do PoupeApp com Docker.
**Todos os comandos são executados na pasta `Poupe-app/poupe-app-back`.**

## Arquivos envolvidos

| Arquivo | Função |
|---|---|
| `docker/postgres/Dockerfile` | Imagem `postgres:17-alpine` com o banco `poupe-app`, o usuário e a senha `postgres` e um healthcheck |
| `docker-compose.yml` | Monta a imagem e sobe o container `poupe-postgres` na porta 5432, com os dados no volume `poupe-pgdata` |

Os dados de conexão são os mesmos do `src/PoupeApp.Web/appsettings.json`, então a API conecta sem nenhuma mudança:

| Host | Porta | Banco | Usuário | Senha |
|---|---|---|---|---|
| localhost | 5432 | poupe-app | postgres | postgres |

## Pré-requisito

Ter o **Docker Desktop** instalado e aberto. Para conferir:

```bash
docker --version
docker compose version
```

Se ainda não tiver o Docker, dá para instalar pelo terminal com `winget install Docker.DockerDesktop`. Depois da instalação, abra o Docker Desktop e espere ele indicar que está rodando.

## Do zero até a API funcionando

```bash
# 1. Montar a imagem e subir o banco em segundo plano
docker compose up -d --build

# 2. Esperar ficar saudável (a coluna STATUS deve mostrar "healthy")
docker compose ps

# 3. Restaurar as ferramentas do .NET (dotnet-ef)
dotnet tool restore

# 4. Aplicar a migration CriacaoInicial (cria as tabelas, a configuração inicial e as 10 categorias)
dotnet ef database update --project src/PoupeApp.Infra --startup-project src/PoupeApp.Web

# (Opcional) Popular com os dados da planilha: usa o container automaticamente
./scripts/seed/popular-banco.sh voce@exemplo.com   # ou .\scripts\seed\popular-banco.ps1 -Email voce@exemplo.com no Windows
# (o usuário precisa estar cadastrado: no app ou em POST /api/auth/register)

# 5. Rodar a API
dotnet run --project src/PoupeApp.Web --launch-profile http
```

Para testar, abra http://localhost:5211/swagger ou chame `GET http://localhost:5211/api/categorias`, que deve devolver as 10 categorias.

## Comandos do dia a dia (Docker Compose)

| Ação | Comando |
|---|---|
| Subir o banco | `docker compose up -d` |
| Subir remontando a imagem (depois de mudar o Dockerfile) | `docker compose up -d --build` |
| Ver o status e a saúde | `docker compose ps` |
| Ver os logs (Ctrl+C para sair) | `docker compose logs -f postgres` |
| Parar o banco, **mantendo os dados** | `docker compose stop` |
| Iniciar de novo depois de parar | `docker compose start` |
| Remover o container, **mantendo os dados** | `docker compose down` |
| Remover o container **e apagar os dados** | `docker compose down -v` |

## Sem Docker Compose (só Docker)

```bash
# Montar a imagem
docker build -t poupe-postgres docker/postgres

# Subir o container
docker run -d --name poupe-postgres -p 5432:5432 -v poupe-pgdata:/var/lib/postgresql/data poupe-postgres

# Parar, iniciar e remover
docker stop poupe-postgres
docker start poupe-postgres
docker rm -f poupe-postgres

# Apagar os dados
docker volume rm poupe-pgdata
```

Para usar outra senha: `docker run -d --name poupe-postgres -p 5432:5432 -e POSTGRES_PASSWORD=minhasenha -v poupe-pgdata:/var/lib/postgresql/data poupe-postgres`. Depois, atualize a senha na connection string do `appsettings.json`.

## Acessar o banco pelo terminal (psql)

```bash
# Abrir o psql dentro do container
docker exec -it poupe-postgres psql -U postgres -d poupe-app
```

Comandos úteis dentro do psql:

| Comando | O que faz |
|---|---|
| `\dt` | Lista as tabelas |
| `\d "Lancamentos"` | Mostra a estrutura de uma tabela |
| `SELECT * FROM "Categorias";` | Consulta as categorias |
| `SELECT * FROM "__EFMigrationsHistory";` | Mostra as migrations aplicadas |
| `\q` | Sai do psql |

> As tabelas foram criadas pelo EF Core com letras maiúsculas, então o nome precisa ir **entre aspas duplas** (`"Categorias"`).

## Backup e restauração

```bash
# Gerar o backup em um arquivo .sql
docker exec poupe-postgres pg_dump -U postgres -d poupe-app > backup.sql

# Restaurar o backup (no Git Bash ou no cmd)
docker exec -i poupe-postgres psql -U postgres -d poupe-app < backup.sql
```

No PowerShell, o `<` não funciona; use `Get-Content backup.sql | docker exec -i poupe-postgres psql -U postgres -d poupe-app`.

## Problemas comuns

| Sintoma | Causa e solução |
|---|---|
| `docker: command not found` ou `error during connect` | O Docker Desktop não está instalado ou não está aberto |
| `Bind for 0.0.0.0:5432 failed: port is already allocated` | Outro PostgreSQL já usa a porta 5432. Pare o outro serviço ou troque para `"5433:5432"` no `docker-compose.yml` e use `Port=5433` na connection string |
| A API dá `password authentication failed` depois de trocar a senha | As variáveis `POSTGRES_*` só valem na **primeira** criação do volume. Rode `docker compose down -v` e depois `docker compose up -d` (isso apaga os dados) |
| A API dá `Failed to connect to 127.0.0.1:5432` | O container não está rodando ou ainda não está saudável. Confira com `docker compose ps` |
| A API dá `relation "Categorias" does not exist` | A migration não foi aplicada. Rode o passo 4 de "Do zero até a API funcionando" |
| O STATUS fica em `starting` por muito tempo | Veja o motivo com `docker compose logs postgres` |
