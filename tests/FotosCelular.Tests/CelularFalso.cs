using FotosCelular.App.Servicos;
using FotosCelular.Core;

namespace FotosCelular.Tests;

/// <summary>Celular em memória, com falhas programáveis.</summary>
internal sealed class CelularFalso(OrigemInfo info) : IOrigemFotos
{
    private readonly Dictionary<string, byte[]> _conteudos = [];
    private readonly List<Foto> _fotos = [];

    public OrigemInfo Info { get; } = info;

    public bool Ligado { get; set; } = true;

    public bool Descartado { get; private set; }

    /// <summary>Executado antes de cada cópia; pode lançar para simular um erro.</summary>
    public Action<Foto, Stream>? AntesDeCopiar { get; set; }

    /// <summary>Entrega o conteúdo aos poucos, como o cabo USB.</summary>
    public bool EmPedacos { get; set; }

    public Foto Adicionar(string nome, byte[] conteudo, DateTime? data = null, long? tamanho = null)
    {
        var foto = new Foto($"id{_fotos.Count}", nome, data, tamanho ?? conteudo.Length);
        _fotos.Add(foto);
        _conteudos[foto.Id] = conteudo;
        return foto;
    }

    public void Remover(string nome) => _fotos.RemoveAll(f => f.Nome == nome);

    public bool Responde() => Ligado;

    public Task<IReadOnlyList<Foto>> ListarAsync(
        TipoMidia midia, IProgress<int>? encontradas, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Foto>>([.. _fotos.Where(f => ArquivosDeImagem.Atende(f.Nome, midia))]);

    public Task<byte[]?> ObterMiniaturaAsync(Foto foto, CancellationToken ct) => Task.FromResult<byte[]?>(null);

    public async Task CopiarAsync(Foto foto, Stream destino, CancellationToken ct)
    {
        AntesDeCopiar?.Invoke(foto, destino);
        ct.ThrowIfCancellationRequested();
        foreach (var pedaco in EmPedacos ? _conteudos[foto.Id].Chunk(256 * 1024) : [_conteudos[foto.Id]])
        {
            await destino.WriteAsync(pedaco, ct);
        }
    }

    public void Dispose() => Descartado = true;
}

internal sealed class ServicoFalso : IServicoCelulares
{
    public List<CelularFalso> Ligados { get; } = [];

    public Task<IReadOnlyList<OrigemInfo>> ListarAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<OrigemInfo>>([.. Ligados.Select(c => c.Info)]);

    /// <summary>Quando definido, a conexão só termina depois desta tarefa.</summary>
    public Task Espera { get; set; } = Task.CompletedTask;

    public int Conexoes { get; private set; }

    public async Task<IOrigemFotos> ConectarAsync(OrigemInfo celular, CancellationToken ct)
    {
        Conexoes++;
        await Espera;
        return Ligados.First(c => c.Info == celular);
    }
}

internal sealed class SeletorFalso : ISeletorPasta
{
    public string? Resposta { get; set; }

    public string? Escolher(string titulo, string? atual) => Resposta;
}

public abstract class ComPastaTemporaria : IDisposable
{
    protected string Pasta { get; } = Directory.CreateTempSubdirectory("FotosCelularTestes").FullName;

    public void Dispose()
    {
        Directory.Delete(Pasta, recursive: true);
        GC.SuppressFinalize(this);
    }

    protected string[] Arquivos() =>
        [.. Directory.GetFiles(Pasta).Select(a => Path.GetFileName(a)).Order(StringComparer.Ordinal)];
}
