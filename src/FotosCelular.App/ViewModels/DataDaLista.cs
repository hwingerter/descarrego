using System.Globalization;

namespace FotosCelular.App.ViewModels;

/// <summary>Uma linha do painel de datas: todas as datas, um dia ou os arquivos sem data.</summary>
public sealed record DataDaLista(FiltroData Filtro, DateTime? Dia, string Nome, string Quantidade, string Contagem)
{
    private static readonly CultureInfo Portugues = CultureInfo.GetCultureInfo("pt-BR");

    /// <summary>"seg", "ter", "qua"…; vazio nas linhas que não são de um dia.</summary>
    public string DiaDaSemana => Dia?.ToString("ddd", Portugues).TrimEnd('.') ?? "";

    /// <summary>Lido em voz alta pelos leitores de tela.</summary>
    public override string ToString() =>
        Dia is { } dia ? $"{Nome}, {dia.ToString("dddd", Portugues)}, {Contagem}" : $"{Nome}, {Contagem}";
}
