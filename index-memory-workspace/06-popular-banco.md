# 06: Popular o banco (dados de desenvolvimento)

Scripts para carregar no PostgreSQL os mesmos dados que o app usa: os da planilha `Compromisso_melhorado.xlsx`, que estão em `poupe-app-Front-end/src/data/seed.ts`.

> ⚠️ **Só para desenvolvimento.** A carga **apaga** todos os lançamentos, meses e parcelamentos antes de inserir os dados.

## Arquivos

Todos ficam em `poupe-app-back/scripts/seed/`.

| Arquivo | Para quê |
|---|---|
| `popular-banco.ps1` | Comando para **Windows** (PowerShell) |
| `popular-banco.sh` | Comando para **Linux/macOS** (e Git Bash) |
| `popular-banco.sql` | A carga em si: 6 parcelamentos, 12 meses de 2026 e 149 lançamentos. É **gerado**; não edite à mão |
| `limpar-dados.sql` | Volta o banco ao estado logo depois das migrations |
| `gerar-seed.js` | Gera o `popular-banco.sql` a partir do `seed.ts` |

## Pré-requisitos

1. PostgreSQL rodando: com Docker (`docker compose up -d`) ou instalado na máquina.
2. Migrations aplicadas:
   ```bash
   dotnet ef database update --project src/PoupeApp.Infra --startup-project src/PoupeApp.Web
   ```

## Comandos

Execute dentro de `poupe-app-back`.

**Windows (PowerShell):**
```powershell
.\scripts\seed\popular-banco.ps1            # popula com os dados da planilha
.\scripts\seed\popular-banco.ps1 -Limpar    # volta ao estado pós-migration
```

> Se o PowerShell bloquear o script ("execução de scripts foi desabilitada"), rode uma vez: `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`.

**Linux/macOS (bash):**
```bash
./scripts/seed/popular-banco.sh             # popula com os dados da planilha
./scripts/seed/popular-banco.sh --limpar    # volta ao estado pós-migration
```

Ao final, o script mostra um resumo como este:

```
     tabela      | registros
-----------------+-----------
 Categorias      |        10
 Parcelamentos   |         6
 MesesReferencia |        12
 Lancamentos     |       149
```

### Como o script encontra o banco

1. Se o container Docker **`poupe-postgres`** estiver rodando, o script usa o `psql` de dentro dele. Assim não é preciso ter o `psql` instalado.
2. Se não, usa o **`psql` da máquina**: o que estiver no PATH ou, no Windows, o de `C:\Program Files\PostgreSQL\<versão>\bin`.

Por padrão, a conexão é a mesma do `appsettings.json` (`localhost:5432`, banco `poupe-app`, usuário e senha `postgres`). Para outro banco, defina as variáveis do PostgreSQL antes de rodar:

```bash
PGHOST=meu-servidor PGPORT=5433 PGPASSWORD=outra ./scripts/seed/popular-banco.sh
```
```powershell
$env:PGPORT = '5433'; $env:PGPASSWORD = 'outra'; .\scripts\seed\popular-banco.ps1
```

### Sem os scripts (psql direto)

```bash
# psql da máquina
psql -h localhost -U postgres -d poupe-app -v ON_ERROR_STOP=1 -f scripts/seed/popular-banco.sql

# Docker
docker cp scripts/seed/popular-banco.sql poupe-postgres:/tmp/seed.sql
docker exec poupe-postgres psql -U postgres -d poupe-app -v ON_ERROR_STOP=1 -f /tmp/seed.sql
```

O arquivo também pode ser aberto e executado no pgAdmin ou no DBeaver.

## O que a carga faz

Tudo roda em **uma única transação**: se qualquer passo falhar, nada é gravado e o banco fica como estava. Pode ser rodada quantas vezes quiser, e o resultado é sempre o mesmo.

1. Apaga lançamentos, meses e parcelamentos e reinicia os IDs. As categorias e a configuração não são apagadas.
2. Atualiza a configuração: renda base de R$ 6.000,00 e alerta de 90%.
3. Garante as 10 categorias, sem duplicar as que já existem.
4. Insere os 6 parcelamentos da aba "Parcelas".
5. Insere os 12 meses de 2026, com renda base, renda extra e valores à parte.
6. Insere os 149 lançamentos. Mês, categoria e parcelamento são ligados **pelo nome**, então o script não depende dos IDs.
7. Confere se todos os 149 foram inseridos; se não, desfaz tudo.

### Como os dados da planilha viram dados do banco

| Na planilha/app | No banco |
|---|---|
| Status `Pago` / `Pendente` | Igual |
| Status **vazio** (19 lançamentos) | **`Pendente`**: o banco só aceita Pago ou Pendente, e Pendente é o padrão da entidade |
| Parcela `3/10`, `1º`, `8` | `NumeroParcela` = 3, 1, 8. `Ultima` fica sem número |
| Lançamento de parcela com parcelamento cadastrado (TV, Viagem, Nubank, Teclado, Bifê, TV do papai) | Ligado ao parcelamento (`ParcelamentoId`). São 25 lançamentos |
| Lançamentos "Renner" | Ficam só com o número da parcela: a planilha não tem parcelamento da Renner |
| Categoria vazia | `Outros` (não ocorre nos dados atuais) |
| Renda base do mês | A do mês, se o app tiver uma; senão, a da configuração |

**Conferido:** renda, gastos e positivo de cada um dos 12 meses calculados pelo banco são **iguais** aos calculados pelas fórmulas do app.

**Diferença esperada no "pendente":** no app, um status vazio não conta como pendente; no banco, ele vira Pendente. Por isso o total pendente fica maior nos meses 3, 6, 7, 8, 9 e 12 (em dezembro, todos os 12 lançamentos estão sem status). Se o certo for tratar o vazio como Pago, basta trocar a função `status` em `gerar-seed.js` e gerar de novo.

## Atualizar a carga quando o seed.ts mudar

Na raiz do repositório, com as dependências do front-end instaladas (`npm ci` em `poupe-app-Front-end`), rode:

```bash
node poupe-app-back/scripts/seed/gerar-seed.js
```

Ele regrava o `popular-banco.sql`. Versione o arquivo gerado junto com a mudança do `seed.ts`.
