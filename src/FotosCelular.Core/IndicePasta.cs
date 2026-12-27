using System.Text.RegularExpressions;

namespace FotosCelular.Core;

/// <summary>
/// Retrato dos arquivos de uma pasta, para saber quais fotos já foram descarregadas.
/// Uma foto é considerada a mesma quando nome e tamanho coincidem.
/// </summary>
public sealed partial class IndicePasta
{
    private readonly HashSet<(string Nome, long Tamanho)> _arquivos = [];

    public static IndicePasta Ler(string pasta)
    {
        var indice = new IndicePasta();
        try
        {
            if (Directory.Exists(pasta))
            {
                foreach (var arquivo in new DirectoryInfo(pasta).EnumerateFiles())
                {
                    indice.Adicionar(arquivo.Name, arquivo.Length);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Pasta sem acesso: nada consta como descarregado. O erro aparece ao copiar.
        }

        return indice;
    }

    public bool Contem(Foto foto) =>
        _arquivos.Contains((Chave(ArquivosDeImagem.NomeSeguro(foto.Nome)), foto.Tamanho));

    public void Adicionar(string nome, long tamanho)
    {
        _arquivos.Add((Chave(nome), tamanho));

        // "IMG_0001 (2).JPG" foi gravado assim porque já havia outra IMG_0001.JPG.
        var original = Sufixo().Replace(nome, "$1");
        if (original != nome)
        {
            _arquivos.Add((Chave(original), tamanho));
        }
    }

    private static string Chave(string nome) => nome.ToUpperInvariant();

    [GeneratedRegex(@" \(\d+\)(\.[^.]+)$")]
    private static partial Regex Sufixo();
}
