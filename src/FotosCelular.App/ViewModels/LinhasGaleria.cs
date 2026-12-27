using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace FotosCelular.App.ViewModels;

/// <summary>
/// Uma linha da galeria: o cabeçalho de um dia ou uma fileira de fotos ou de nomes.
/// Com linhas simples a lista pode ser virtualizada e aguenta milhares de fotos.
/// </summary>
public abstract class LinhaGaleria : ObservableObject;

public sealed class LinhaFotos(IReadOnlyList<FotoViewModel> fotos) : LinhaGaleria
{
    public IReadOnlyList<FotoViewModel> Fotos { get; } = fotos;
}

/// <summary>Uma fileira do modo lista: só os nomes dos arquivos, lado a lado.</summary>
public sealed class LinhaNomes(IReadOnlyList<FotoViewModel> fotos) : LinhaGaleria
{
    public IReadOnlyList<FotoViewModel> Fotos { get; } = fotos;
}

public sealed class LinhaDia(DateTime? dia, IReadOnlyList<FotoViewModel> fotos, Vocabulario palavras) : LinhaGaleria
{
    private static readonly CultureInfo Portugues = CultureInfo.GetCultureInfo("pt-BR");

    public IReadOnlyList<FotoViewModel> Fotos { get; } = fotos;

    public string Titulo { get; } = Formatar(dia, DateTime.Today.Year);

    public string Contagem { get; } = palavras.Contar(fotos.Count);

    public bool TodasSelecionadas => Fotos.All(f => f.Selecionada);

    public string TextoAcao => TodasSelecionadas ? "Desmarcar o dia" : "Selecionar o dia";

    public void Atualizar() => OnPropertyChanged(nameof(TextoAcao));

    public static string Formatar(DateTime? dia, int anoAtual)
    {
        if (dia is not { } d)
        {
            return "Sem data";
        }

        var texto = d.ToString(d.Year == anoAtual ? "dddd, d 'de' MMMM" : "dddd, d 'de' MMMM 'de' yyyy", Portugues);
        return char.ToUpper(texto[0], Portugues) + texto[1..];
    }
}
