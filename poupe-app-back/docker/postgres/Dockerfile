# PostgreSQL para desenvolvimento do PoupeApp
# Build: docker build -t poupe-postgres docker/postgres
# Run:   docker run -d --name poupe-postgres -p 5432:5432 -v poupe-pgdata:/var/lib/postgresql/data poupe-postgres
FROM postgres:17-alpine

# Valores padrão iguais aos de src/PoupeApp.Web/appsettings.json (apenas desenvolvimento).
# Para sobrescrever na execução: docker run -e POSTGRES_PASSWORD=outra ...
ENV POSTGRES_DB=poupe-app \
    POSTGRES_USER=postgres \
    POSTGRES_PASSWORD=postgres

HEALTHCHECK --interval=5s --timeout=3s --retries=10 \
    CMD pg_isready -U "$POSTGRES_USER" -d "$POSTGRES_DB" || exit 1

EXPOSE 5432
