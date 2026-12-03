namespace PoupeApp.Application.Common.Paginacao;

// Resultado paginado: os itens da página e o total de itens que atendem ao filtro (sem paginação)
public record Pagina<T>(IReadOnlyList<T> Itens, int Total);
