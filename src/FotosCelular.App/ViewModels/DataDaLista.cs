namespace FotosCelular.App.ViewModels;

/// <summary>Uma linha do painel de datas: todas as datas, um dia ou as fotos sem data.</summary>
public sealed record DataDaLista(FiltroData Filtro, DateTime? Dia, string Nome, string Quantidade)
{
    /// <summary>Lido em voz alta pelos leitores de tela.</summary>
    public override string ToString() => $"{Nome}, {Quantidade} {(Quantidade == "1" ? "foto" : "fotos")}";
}
