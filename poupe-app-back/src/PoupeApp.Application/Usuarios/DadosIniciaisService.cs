using PoupeApp.Application.Common.Interfaces;
using PoupeApp.Domain.Entities;

namespace PoupeApp.Application.Usuarios;

public class DadosIniciaisService(
    IConfiguracaoRepository configuracoes,
    ICategoriaRepository categorias,
    IUnitOfWork unitOfWork) : IDadosIniciaisService
{
    // Categorias com que todo usuário novo começa (as mesmas da planilha original)
    public static readonly IReadOnlyList<string> CategoriasPadrao =
    [
        "Moradia", "Contas", "Alimentação", "Saúde e bem-estar", "Educação",
        "Pessoal", "Compras", "Impostos", "Parcelamentos", "Outros"
    ];

    public const decimal PercentualAlertaPadrao = 0.90m;

    public async Task GarantirAsync(CancellationToken cancellationToken = default)
    {
        if (await configuracoes.ObterAsync(cancellationToken) is not null)
            return; // usuário já inicializado

        // Renda base começa em 0: o usuário informa a dele nos Ajustes
        configuracoes.Adicionar(new Configuracao { RendaMensalBase = 0m, PercentualAlerta = PercentualAlertaPadrao });

        if ((await categorias.ListarAsync(cancellationToken)).Count == 0)
            foreach (var nome in CategoriasPadrao)
                categorias.Adicionar(new Categoria { Nome = nome });

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
