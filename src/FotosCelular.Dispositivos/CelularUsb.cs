using System.Collections.Concurrent;
using FotosCelular.Core;
using MediaDevices;

namespace FotosCelular.Dispositivos;

internal sealed class CelularUsb(MediaDevice dispositivo, OrigemInfo info) : IOrigemFotos
{
    private const int TamanhoBloco = 256 * 1024;

    // Sem miniatura pronta, ler a foto inteira só compensa em arquivos pequenos.
    private const long LimiteParaLerInteira = 8 * 1024 * 1024;

    private static readonly string[] PastasAndroid = ["DCIM", "Pictures"];

    private readonly ConcurrentDictionary<string, MediaFileInfo> _arquivos = new();

    // O protocolo atende um pedido por vez.
    private readonly SemaphoreSlim _acesso = new(1, 1);

    public OrigemInfo Info { get; } = info;

    public bool Responde()
    {
        try
        {
            // IsConnected só informa que a sessão foi aberta; listar obriga o aparelho a responder.
            return dispositivo.IsConnected && dispositivo.GetRootDirectory().EnumerateDirectories().Any();
        }
        catch (Exception)
        {
            return false;
        }
    }

    public async Task<IReadOnlyList<Foto>> ListarAsync(
        TipoMidia midia, IProgress<int>? encontradas, CancellationToken ct)
    {
        await _acesso.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await Task.Run(() => Listar(midia, encontradas, ct), ct).ConfigureAwait(false);
        }
        finally
        {
            _acesso.Release();
        }
    }

    public async Task<byte[]?> ObterMiniaturaAsync(Foto foto, CancellationToken ct)
    {
        await _acesso.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var arquivo = Arquivo(foto);
            var miniatura = await LerAsync(arquivo.OpenThumbnailAsync, ct).ConfigureAwait(false);
            return miniatura is null && foto.Tamanho <= LimiteParaLerInteira && !ArquivosDeImagem.EhVideo(foto.Nome)
                ? await LerAsync(arquivo.OpenReadAsync, ct).ConfigureAwait(false)
                : miniatura;
        }
        finally
        {
            _acesso.Release();
        }
    }

    public async Task CopiarAsync(Foto foto, Stream destino, CancellationToken ct)
    {
        await _acesso.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var origem = await Arquivo(foto).OpenReadAsync(ct).ConfigureAwait(false);
            await using (origem.ConfigureAwait(false))
            {
                await origem.CopyToAsync(destino, TamanhoBloco, ct).ConfigureAwait(false);
            }
        }
        finally
        {
            _acesso.Release();
        }
    }

    public void Dispose()
    {
        try
        {
            dispositivo.Dispose();
        }
        catch (Exception)
        {
            // O cabo pode já ter sido retirado; não há mais o que encerrar.
        }
    }

    private static async Task<byte[]?> LerAsync(
        Func<CancellationToken, Task<Stream>> abrir, CancellationToken ct)
    {
        try
        {
            var origem = await abrir(ct).ConfigureAwait(false);
            await using (origem.ConfigureAwait(false))
            {
                using var memoria = new MemoryStream();
                await origem.CopyToAsync(memoria, TamanhoBloco, ct).ConfigureAwait(false);
                return memoria.Length > 0 ? memoria.ToArray() : null;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return null; // Miniatura é opcional: a tela mostra o nome do arquivo no lugar.
        }
    }

    private static DateTime? Data(MediaFileInfo arquivo) =>
        ArquivosDeImagem.DataPeloNome(arquivo.Name)
        ?? arquivo.DateAuthored
        ?? arquivo.CreationTime
        ?? arquivo.LastWriteTime;

    private MediaFileInfo Arquivo(Foto foto) =>
        _arquivos.TryGetValue(foto.Id, out var arquivo)
            ? arquivo
            : throw new FileNotFoundException("O arquivo não está mais na lista do celular.", foto.Nome);

    private List<Foto> Listar(TipoMidia midia, IProgress<int>? encontradas, CancellationToken ct)
    {
        var fotos = new List<Foto>();
        _arquivos.Clear();

        var pendentes = new Stack<MediaDirectoryInfo>(PastasIniciais());
        while (pendentes.TryPop(out var pasta))
        {
            foreach (var item in pasta.EnumerateFileSystemInfos())
            {
                ct.ThrowIfCancellationRequested();
                if (item is MediaDirectoryInfo subpasta)
                {
                    if (!ArquivosDeImagem.EhOculto(subpasta.Name))
                    {
                        pendentes.Push(subpasta);
                    }
                }
                else if (item is MediaFileInfo arquivo
                    && ArquivosDeImagem.Atende(arquivo.Name, midia)
                    && _arquivos.TryAdd(arquivo.Id, arquivo))
                {
                    fotos.Add(new Foto(arquivo.Id, arquivo.Name, Data(arquivo), (long)arquivo.Length));
                    if (fotos.Count % 25 == 0)
                    {
                        encontradas?.Report(fotos.Count);
                    }
                }
            }
        }

        return fotos;
    }

    private IEnumerable<MediaDirectoryInfo> PastasIniciais()
    {
        var armazenamentos = dispositivo.GetRootDirectory().EnumerateDirectories();

        // O iPhone só expõe fotos e vídeos, em DCIM ou direto em pastas por mês, conforme o iOS.
        return Info.Tipo == TipoOrigem.IPhone
            ? armazenamentos
            : armazenamentos
                .SelectMany(a => a.EnumerateDirectories())
                .Where(p => PastasAndroid.Contains(p.Name, StringComparer.OrdinalIgnoreCase));
    }
}
