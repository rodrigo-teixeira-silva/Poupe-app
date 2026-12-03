#!/usr/bin/env bash
# Popula (ou limpa) os dados de DESENVOLVIMENTO de um usuário do Poupe-app.
# O usuário precisa existir (cadastre no app ou em POST /api/auth/register).
#
# Uso:
#   ./scripts/seed/popular-banco.sh voce@exemplo.com            # carrega a planilha para o usuário
#   ./scripts/seed/popular-banco.sh voce@exemplo.com --limpar   # volta o usuário ao estado de usuário novo
#
# Usa o container Docker "poupe-postgres" se estiver rodando; senão usa o psql
# instalado na máquina. Conexão padrão = appsettings.json; sobrescreva com as
# variáveis PGHOST, PGPORT, PGUSER, PGPASSWORD e PGDATABASE.
set -euo pipefail

if [ $# -lt 1 ] || [ "${1#-}" != "$1" ]; then
  echo "Uso: $0 <email-do-usuario> [--limpar]" >&2
  exit 2
fi
email="$1"

dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
arquivo="$dir/popular-banco.sql"
[ "${2:-}" = "--limpar" ] && arquivo="$dir/limpar-dados.sql"
container="poupe-postgres"

export PGHOST="${PGHOST:-localhost}" PGPORT="${PGPORT:-5432}" PGUSER="${PGUSER:-postgres}" \
       PGPASSWORD="${PGPASSWORD:-postgres}" PGDATABASE="${PGDATABASE:-poupe-app}"

echo "Executando $(basename "$arquivo") para '$email' no banco '$PGDATABASE'..."

if command -v docker >/dev/null 2>&1 && \
   [ "$(docker ps --filter "name=^${container}$" --filter status=running --format '{{.Names}}' 2>/dev/null)" = "$container" ]; then
  echo "Usando o container Docker '$container'."
  docker cp "$arquivo" "$container:/tmp/seed.sql" >/dev/null
  docker exec "$container" psql -U "$PGUSER" -d "$PGDATABASE" -v ON_ERROR_STOP=1 -v "email=$email" -f /tmp/seed.sql
elif command -v psql >/dev/null 2>&1; then
  echo "Usando o psql local: $(command -v psql)"
  psql -v ON_ERROR_STOP=1 -v "email=$email" -f "$arquivo"
else
  echo "Erro: nem o container '$container' está rodando nem o psql foi encontrado." >&2
  echo "Suba o banco com 'docker compose up -d' ou instale o PostgreSQL." >&2
  exit 1
fi

echo "Concluído."
