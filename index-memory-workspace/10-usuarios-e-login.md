# 10: Usuários, login e isolamento dos dados

O Poupe-app é **multiusuário**: cada pessoa cria a própria conta, e **cada usuário tem os próprios dados**, ou seja, as próprias categorias, meses, lançamentos, parcelamentos e configuração. Um usuário nunca vê nem altera os dados de outro.

## Como funciona

| Peça | Onde | O que faz |
|---|---|---|
| **ASP.NET Core Identity** | Web (`Program.cs`) + Infra (`Identity/Usuario.cs`) | Cadastro, login e token. As tabelas `AspNetUsers` etc. ficam no mesmo PostgreSQL |
| **Rotas de login** | `/api/auth/*` (`MapIdentityApi`) | `register`, `login`, `refresh`, `manage/info`, troca de senha... |
| **`[Authorize]`** | `ApiControllerBase` | Todos os endpoints de dados exigem login. Sem token, a resposta é **401** em `ProblemDetails` |
| **`IUsuarioAtual`** | Application (contrato) / Web (`Autenticacao/UsuarioAtual.cs`) | Diz quem é o usuário da requisição, lendo o id que vem no token |
| **`IPertenceAoUsuario`** | Domain (`Common/`) | As 5 entidades têm `UsuarioId` (texto). O Domain não depende do Identity |
| **Filtro global** | Infra (`AppDbContext`) | **Toda consulta** devolve só os registros do usuário atual. Sem usuário, não devolve nada |
| **Dono automático** | Infra (`AppDbContext.SaveChanges`) | Registros novos recebem o `UsuarioId` do usuário atual. O dono de um registro nunca muda |
| **Dados iniciais** | Application (`DadosIniciaisService`) + Web (`DadosIniciaisMiddleware`) | No primeiro acesso, cria a configuração (renda 0, alerta 90%) e as 10 categorias padrão |

### Por que o isolamento é seguro

- Os serviços e repositórios **não precisam lembrar** de filtrar por usuário: o filtro global do EF Core se aplica a todas as consultas, inclusive às buscas por id (`Repository.ObterPorIdAsync` usa uma consulta normal, que aplica o filtro).
- Buscar, alterar ou excluir um registro de outro usuário cai no mesmo caminho de "não existe": **404**.
- Referenciar um mês ou uma categoria de outro usuário num lançamento dá **400** ("o mês de referência X não existe").
- Os índices únicos são **por usuário**: (UsuarioId, Nome) nas categorias, (UsuarioId, Ano, Mes) nos meses e (UsuarioId) na configuração. Por isso duas pessoas podem ter a categoria "Lazer" e o mês 05/2026.
- Excluir um usuário no banco apaga **em cascata** todos os dados dele. A chave estrangeira lançamento → categoria é `NO ACTION`, e não `RESTRICT`, para essa cascata funcionar no PostgreSQL. Testado: não sobram registros órfãos.

### Dados iniciais e concorrência

Ao abrir, o app faz várias chamadas em paralelo. Para os dados iniciais não serem criados mais de uma vez:
1. o middleware usa **uma trava por usuário**: as chamadas simultâneas do mesmo usuário esperam a primeira terminar;
2. a criação roda num **escopo próprio**. Se outra instância da API criar os mesmos dados ao mesmo tempo, o índice único recusa a duplicata, e isso é tratado como "já inicializado";
3. o resultado fica em cache por 12 horas, para não consultar o banco a cada requisição.

Esse problema foi encontrado no teste com o PostgreSQL real (o primeiro acesso devolvia 409) e é coberto pelo teste `PrimeiroAcessoComChamadasEmParalelo_CriaDadosIniciaisUmaVezSo`.

## Rotas de login (`/api/auth`)

| Método | Rota | Corpo | Resposta |
|---|---|---|---|
| `POST` | `/api/auth/register` | `{ "email", "password" }` | 200 (vazio) ou 400 com os erros em `errors`, em português |
| `POST` | `/api/auth/login` | `{ "email", "password" }` | `{ tokenType: "Bearer", accessToken, expiresIn: 3600, refreshToken }` ou 401 "E-mail ou senha inválidos." |
| `POST` | `/api/auth/refresh` | `{ "refreshToken" }` | Novo par de tokens (o `accessToken` vale 1 hora) |
| `GET` | `/api/auth/manage/info` | (com token) | `{ email, isEmailConfirmed }` |

As demais rotas do Identity (confirmar e-mail, esqueci a senha, 2FA) existem, mas **não estão configuradas** no app, porque não há envio de e-mail.

**Regras da senha:** 8 caracteres ou mais, com pelo menos um número, uma letra maiúscula e uma minúscula. Caractere especial não é obrigatório. O e-mail é único. As mensagens de erro estão em português (`Autenticacao/IdentityErrosPtBr.cs`).

**Usando a API com token:**
- **Swagger:** faça login em `POST /api/auth/login`, clique em **Authorize** e cole o `accessToken`.
- **Arquivo `.http`:** `src/PoupeApp.Web/PoupeApp.Web.http` tem o passo a passo (criar conta, login e as chamadas com `Authorization: Bearer ...`).

## No app

| Arquivo | Papel |
|---|---|
| `src/screens/LoginScreen.tsx` | Tela de entrar / criar conta, com as mensagens de erro da API |
| `src/api/auth.ts` | `entrar` e `cadastrar` (o cadastro já faz o login em seguida) |
| `src/api/client.ts` | Envia `Authorization: Bearer` em toda chamada. Num **401**, renova o token com o `refreshToken` e repete a chamada uma vez. Se não der, encerra a sessão |
| `src/sessao/armazenamento.ts` | Guarda a sessão entre aberturas: **`expo-secure-store`** no celular (Keychain no iOS, Keystore no Android) e `localStorage` no navegador |
| `src/store.tsx` | `sessao`, `entrar`, `cadastrar` e `sair`. Sem sessão, o app mostra a tela de login |
| `src/screens/ConfigScreen.tsx` | Card "Conta", com o e-mail e o botão **Sair** |

**Fluxo:**
1. Ao abrir, o app lê a sessão salva. Se houver uma, carrega os dados; se não, mostra o login.
2. Depois de 1 hora, o `accessToken` expira; na primeira chamada que receber 401, o app renova o token sozinho, sem o usuário perceber.
3. Se o `refreshToken` também não valer mais, o app mostra "Sua sessão expirou. Entre novamente." e volta para o login.

## Carga de dados de desenvolvimento

A planilha agora é carregada **para um usuário**, que precisa existir antes (cadastre no app ou em `/api/auth/register`):

```bash
./scripts/seed/popular-banco.sh voce@exemplo.com
.\scripts\seed\popular-banco.ps1 -Email voce@exemplo.com
```

Detalhes em [06-popular-banco.md](06-popular-banco.md).

## Migration `MultiUsuario`

Ela cria as tabelas do Identity, inclui o `UsuarioId` (com chave estrangeira) nas 5 tabelas, troca os índices únicos pelos índices por usuário e remove os dados fixos antigos (a configuração Id 1 e as 10 categorias).

> ⚠️ **A migration apaga os dados existentes** de lançamentos, meses, parcelamentos, categorias e configuração. Eles não têm dono e não passariam na nova chave estrangeira. Em desenvolvimento, recarregue a planilha para o seu usuário com o script acima. Em um banco com dados reais, seria preciso, antes da migration, criar o usuário e preencher o `UsuarioId` dos registros existentes, em vez de apagá-los.

## Concorrência (decisão: não implementar agora)

Com os dados separados por usuário, **duas pessoas nunca editam o mesmo registro**. O único conflito possível é o mesmo usuário editar o mesmo item em dois aparelhos no mesmo instante; nesse caso, vale a última gravação, e o app recarrega os dados do servidor depois de cada ação.

Se um dia for necessário: use a coluna de sistema `xmin` do PostgreSQL como token de concorrência (`builder.Property<uint>("xmin").IsRowVersion()` no Npgsql), devolva a versão nos DTOs e exija-a nos `PUT`. O `ErrosDoBanco` já traduz o `DbUpdateConcurrencyException` em 409.

## Próximos passos de segurança (antes de publicar)

- **HTTPS obrigatório** fora de desenvolvimento. O token não pode trafegar em `http://`.
- **Limitar tentativas de login** (`AddRateLimiter` na rota `/api/auth/login`). O Identity já bloqueia a conta depois de várias senhas erradas (*lockout*).
- **Confirmação de e-mail e "esqueci a senha":** configurar um `IEmailSender<Usuario>` real (SMTP ou um serviço de e-mail).
- **Chaves de proteção de dados (Data Protection)** persistidas num lugar compartilhado. Os tokens são cifrados com elas, e chaves que se perdem ao reiniciar o servidor invalidam todas as sessões.
