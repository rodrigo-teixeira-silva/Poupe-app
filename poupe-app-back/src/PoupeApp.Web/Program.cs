using PoupeApp.Application;
using PoupeApp.Infra;
using PoupeApp.Web.ErrorHandling;

var builder = WebApplication.CreateBuilder(args);

// Camadas
builder.Services.AddApplication();
builder.Services.AddInfra(builder.Configuration);

// Web
builder.Services.AddControllers();
builder.Services.AddOpenApi();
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

app.UseAuthorization();

app.MapControllers();

app.Run();

// Torna a classe Program visível aos testes de integração (WebApplicationFactory)
public partial class Program;
