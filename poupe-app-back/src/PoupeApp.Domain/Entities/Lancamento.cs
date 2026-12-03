using PoupeApp.Domain.Common;
using PoupeApp.Domain.Enums;

namespace PoupeApp.Domain.Entities;

// Cada linha das abas mensais (Descrição | Categoria | Parcela | Valor | Status)
public class Lancamento : IPertenceAoUsuario
{
    public int LancamentoId { get; set; }

    // Dono do registro (preenchido automaticamente ao salvar)
    public string UsuarioId { get; set; } = string.Empty;

    public string Descricao { get; set; } = string.Empty;

    public decimal Valor { get; set; }

    // Usado só em Set/Out/2026, quando a planilha tinha 2 colunas de valores ("Valor alt.")
    public decimal? ValorAlternativo { get; set; }

    public StatusLancamento Status { get; set; } = StatusLancamento.Pendente;

    // ----- Relacionamentos -----
    public int MesReferenciaId { get; set; }
    public MesReferencia? MesReferencia { get; set; }

    public int CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    // Opcional: preenchido quando o lançamento é uma parcela (campo "Parcela (opcional)" do app, ex.: 3/10)
    public int? ParcelamentoId { get; set; }
    public Parcelamento? Parcelamento { get; set; }

    // Número da parcela neste lançamento (o "3" de 3/10). O total vem de Parcelamento.NumeroParcelas
    public int? NumeroParcela { get; set; }

    // ----- Calculado (ignorado no banco, ver LancamentoConfiguration) -----
    public string? ParcelaTexto =>
        ParcelamentoId.HasValue && NumeroParcela.HasValue && Parcelamento != null
            ? $"{NumeroParcela}/{Parcelamento.NumeroParcelas}"
            : null;
}
