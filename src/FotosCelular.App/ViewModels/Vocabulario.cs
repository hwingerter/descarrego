using System.Globalization;
using FotosCelular.Core;

namespace FotosCelular.App.ViewModels;

/// <summary>As palavras da tela para o que está sendo listado, com o gênero certo: "3 fotos novas", "3 vídeos novos".</summary>
public sealed class Vocabulario
{
    public static readonly Vocabulario Foto = new("foto", "fotos", "a");
    public static readonly Vocabulario Video = new("vídeo", "vídeos", "o");

    private static readonly CultureInfo Portugues = CultureInfo.GetCultureInfo("pt-BR");

    private readonly string _genero;

    private Vocabulario(string singular, string plural, string genero)
    {
        Singular = singular;
        Plural = plural;
        _genero = genero;
    }

    public string Singular { get; }

    public string Plural { get; }

    public string Nenhum => _genero == "a" ? "Nenhuma" : "Nenhum";

    public string TodosOs => _genero == "a" ? "Todas as" : "Todos os";

    public string Os => _genero + "s";

    public static Vocabulario De(TipoMidia midia) => midia == TipoMidia.Video ? Video : Foto;

    /// <summary>Completa a palavra com o gênero: "selecionad" vira "selecionada" ou "selecionados".</summary>
    public string Flexionar(string raiz, bool plural = false) => raiz + _genero + (plural ? "s" : "");

    /// <summary>"1 foto", "3 vídeos" ou, com adjetivo, "3 vídeos copiados".</summary>
    public string Contar(int n, string? raiz = null) =>
        n.ToString(Portugues) + " " + (n == 1 ? Singular : Plural)
            + (raiz is null ? "" : " " + Flexionar(raiz, n != 1));
}
