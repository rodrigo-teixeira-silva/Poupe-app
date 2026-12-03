<#
.SYNOPSIS
  Popula (ou limpa) os dados de DESENVOLVIMENTO de um usuário do Poupe-app.

.DESCRIPTION
  O usuário precisa existir (cadastre no app ou em POST /api/auth/register).
  Usa o container Docker "poupe-postgres" se estiver rodando; senão usa o psql
  instalado na máquina (PATH ou C:\Program Files\PostgreSQL\<versão>\bin).
  Conexão padrão = appsettings.json; sobrescreva com as variáveis PGHOST,
  PGPORT, PGUSER, PGPASSWORD e PGDATABASE.

.EXAMPLE
  .\scripts\seed\popular-banco.ps1 -Email voce@exemplo.com            # carrega a planilha para o usuário
  .\scripts\seed\popular-banco.ps1 -Email voce@exemplo.com -Limpar    # volta o usuário ao estado de usuário novo
#>
param(
    [Parameter(Mandatory = $true)][string]$Email,
    [switch]$Limpar
)

$ErrorActionPreference = 'Stop'
$arquivo = Join-Path $PSScriptRoot ($(if ($Limpar) { 'limpar-dados.sql' } else { 'popular-banco.sql' }))
$container = 'poupe-postgres'

if (-not $env:PGHOST)     { $env:PGHOST = 'localhost' }
if (-not $env:PGPORT)     { $env:PGPORT = '5432' }
if (-not $env:PGUSER)     { $env:PGUSER = 'postgres' }
if (-not $env:PGPASSWORD) { $env:PGPASSWORD = 'postgres' }
if (-not $env:PGDATABASE) { $env:PGDATABASE = 'poupe-app' }

Write-Host "Executando $(Split-Path $arquivo -Leaf) para '$Email' no banco '$env:PGDATABASE'..."

# 1) Container Docker do projeto rodando?
$usarDocker = $false
if (Get-Command docker -ErrorAction SilentlyContinue) {
    $rodando = docker ps --filter "name=^$container$" --filter 'status=running' --format '{{.Names}}' 2>$null
    $usarDocker = ($rodando -eq $container)
}

if ($usarDocker) {
    Write-Host "Usando o container Docker '$container'."
    docker cp $arquivo "${container}:/tmp/seed.sql" | Out-Null
    docker exec $container psql -U $env:PGUSER -d $env:PGDATABASE -v ON_ERROR_STOP=1 -v "email=$Email" -f /tmp/seed.sql
} else {
    # 2) psql local
    $psql = (Get-Command psql -ErrorAction SilentlyContinue).Source
    if (-not $psql) {
        $psql = Get-ChildItem 'C:\Program Files\PostgreSQL\*\bin\psql.exe' -ErrorAction SilentlyContinue |
            Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
    }
    if (-not $psql) {
        throw "Nem o container '$container' está rodando nem o psql foi encontrado. Suba o banco com 'docker compose up -d' ou instale o PostgreSQL."
    }
    Write-Host "Usando o psql local: $psql"
    & $psql -v ON_ERROR_STOP=1 -v "email=$Email" -f $arquivo
}

if ($LASTEXITCODE -ne 0) { throw "Falha ao executar $(Split-Path $arquivo -Leaf) (código $LASTEXITCODE). Nada foi gravado." }
Write-Host 'Concluído.' -ForegroundColor Green
