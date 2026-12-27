using System.Globalization;
using System.Text.RegularExpressions;

namespace FotosCelular.Core;

/// <summary>Regras sobre nomes de arquivos de imagem e de vídeo vindos do celular.</summary>
public static partial class ArquivosDeImagem
{
    private static readonly HashSet<string> Extensoes = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".heic", ".heif", ".gif", ".webp", ".bmp", ".dng", ".tif", ".tiff", ".avif",
    };

    private static readonly HashSet<string> ExtensoesDeVideo = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mov", ".m4v", ".3gp", ".3g2", ".avi", ".mkv", ".webm", ".mts", ".m2ts", ".wmv", ".mpg", ".mpeg",
    };

    /// <summary>Ignora ocultos: o Android guarda miniaturas e a lixeira em nomes que começam com ponto.</summary>
    public static bool EhImagem(string nome) =>
        !EhOculto(nome) && Extensoes.Contains(Path.GetExtension(nome));

    public static bool EhVideo(string nome) =>
        !EhOculto(nome) && ExtensoesDeVideo.Contains(Path.GetExtension(nome));

    public static bool Atende(string nome, TipoMidia midia) =>
        midia == TipoMidia.Video ? EhVideo(nome) : EhImagem(nome);

    public static bool EhOculto(string nome) => nome.StartsWith('.');

    /// <summary>
    /// Lê a data em nomes como 20261224_210900.jpg ou IMG_20261224_210900.jpg.
    /// Nomes PXL_ (Google Pixel) ficam de fora porque trazem a hora em UTC.
    /// </summary>
    public static DateTime? DataPeloNome(string nome)
    {
        if (nome.StartsWith("PXL_", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var m = DataHora().Match(nome);
        return m.Success
            && DateTime.TryParseExact(
                m.Groups[1].Value + m.Groups[2].Value,
                "yyyyMMddHHmmss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var data)
            && data.Year >= 1990
            ? data
            : null;
    }

    /// <summary>Troca o que o Windows não aceita, para que o nome nunca saia da pasta de destino.</summary>
    public static string NomeSeguro(string nome)
    {
        var invalidos = Path.GetInvalidFileNameChars();
        var limpo = string.Concat(nome.Select(c => invalidos.Contains(c) ? '_' : c)).TrimEnd(' ', '.');
        return limpo.Length == 0 ? "arquivo" : limpo;
    }

    [GeneratedRegex(@"(?<!\d)(\d{8})[_-](\d{6})")]
    private static partial Regex DataHora();
}
