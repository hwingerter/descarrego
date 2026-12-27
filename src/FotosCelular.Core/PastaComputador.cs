namespace FotosCelular.Core;

/// <summary>Uma pasta do computador, com as subpastas, usada como origem das fotos. Só lê os arquivos.</summary>
public sealed class PastaComputador(OrigemInfo info) : IOrigemFotos
{
    private const int TamanhoBloco = 256 * 1024;

    private static readonly EnumerationOptions Busca = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint,
    };

    public OrigemInfo Info { get; } = info;

    /// <summary>O caminho da pasta serve de identificador.</summary>
    public static OrigemInfo Descrever(string pasta) => new(pasta, pasta, TipoOrigem.Computador);

    public bool Responde() => Directory.Exists(Info.Id);

    public Task<IReadOnlyList<Foto>> ListarFotosAsync(IProgress<int>? encontradas, CancellationToken ct) =>
        Task.Run<IReadOnlyList<Foto>>(() => Listar(encontradas, ct), ct);

    public async Task<byte[]?> ObterMiniaturaAsync(Foto foto, CancellationToken ct)
    {
        try
        {
            return await File.ReadAllBytesAsync(foto.Id, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null; // Miniatura é opcional: a tela mostra o nome do arquivo no lugar.
        }
    }

    public async Task CopiarAsync(Foto foto, Stream destino, CancellationToken ct)
    {
        var origem = new FileStream(
            foto.Id, FileMode.Open, FileAccess.Read, FileShare.Read, TamanhoBloco, useAsync: true);
        await using (origem.ConfigureAwait(false))
        {
            await origem.CopyToAsync(destino, TamanhoBloco, ct).ConfigureAwait(false);
        }
    }

    public void Dispose()
    {
        // Nada fica aberto entre uma leitura e outra.
    }

    private List<Foto> Listar(IProgress<int>? encontradas, CancellationToken ct)
    {
        var fotos = new List<Foto>();
        foreach (var arquivo in new DirectoryInfo(Info.Id).EnumerateFiles("*", Busca))
        {
            ct.ThrowIfCancellationRequested();
            if (!ArquivosDeImagem.EhImagem(arquivo.Name))
            {
                continue;
            }

            // A data de criação no Windows é a da cópia; a de alteração costuma ser a da foto.
            var data = ArquivosDeImagem.DataPeloNome(arquivo.Name) ?? arquivo.LastWriteTime;
            fotos.Add(new Foto(arquivo.FullName, arquivo.Name, data, arquivo.Length));
            if (fotos.Count % 100 == 0)
            {
                encontradas?.Report(fotos.Count);
            }
        }

        return fotos;
    }
}
