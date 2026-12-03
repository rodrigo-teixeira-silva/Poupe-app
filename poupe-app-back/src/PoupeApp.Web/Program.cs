using System.Text.Json.Serialization;
using PoupeApp.Application;
using PoupeApp.Infra;
using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Infra.Identity;
using PoupeApp.Infra.Persistence;
using PoupeApp.Web.Autenticacao;
using PoupeApp.Web.ErrorHandling;

var builder = WebApplication.CreateBuilder(args);

// Camadas
builder.Services.AddApplication();
builder.Services.AddInfra(builder.Configuration);

// Web
// Enums no JSON como texto (ex.: "status": "Pago"), na entrada e na saída
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// CORS: só necessário para o app rodando no navegador (Expo Web). App nativo (celular) não usa CORS.
// As origens permitidas ficam em "Cors:OrigensPermitidas" (appsettings.Development.json).
const string PoliticaCors = "AppPoupe";
var origensPermitidas = builder.Configuration.GetSection("Cors:OrigensPermitidas").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy(PoliticaCors, policy =>
    policy.WithOrigins(origensPermitidas).AllowAnyHeader().AllowAnyMethod()
        .WithExposedHeaders(PoupeApp.Web.Controllers.LancamentosController.CabecalhoTotal)));
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerNoSwagger>());

// Usuários e login (ASP.NET Core Identity): cadastro, login e renovação do token em /api/auth.
// O token é do tipo "bearer" (enviado no cabeçalho Authorization).
builder.Services.AddIdentityApiEndpoints<Usuario>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<IdentityErrosPtBr>();
builder.Services.AddAuthorization();

// Usuário da requisição atual (usado pelo AppDbContext para isolar os dados de cada usuário)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioAtual, UsuarioAtual>();
builder.Services.AddMemoryCache();
builder.Services.AddTratamentoDeErros();

var app = builder.Build();

// Tratamento global de erros: primeiro do pipeline
app.UseTratamentoDeErros();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "PoupeApp API v1");
    });
    app.MapGet("/", () => Results.Redirect("/swagger"));
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors(PoliticaCors);

app.UseAuthentication();
app.UseAuthorization();

// Primeira requisição de cada usuário: cria a configuração e as categorias padrão
app.UseMiddleware<DadosIniciaisMiddleware>();

app.MapControllers();

// POST /api/auth/register, /api/auth/login, /api/auth/refresh, GET /api/auth/manage/info ...
app.MapGroup("/api/auth").WithTags("Autenticação").MapIdentityApi<Usuario>();

app.Run();

// Torna a classe Program visível aos testes de integração (WebApplicationFactory)
public partial class Program;
