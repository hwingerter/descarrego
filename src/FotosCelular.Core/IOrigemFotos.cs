namespace FotosCelular.Core;

/// <summary>
/// Acesso às fotos de um celular ou de uma pasta. O contrato é só de leitura, de propósito:
/// o programa não tem como apagar nem alterar nada na origem.
/// </summary>
public interface IOrigemFotos : IDisposable
{
    OrigemInfo Info { get; }

    /// <summary>Verifica se a origem ainda está disponível. Pode demorar; não chame da tela.</summary>
    bool Responde();

    Task<IReadOnlyList<Foto>> ListarAsync(TipoMidia midia, IProgress<int>? encontradas, CancellationToken ct);

    /// <summary>Imagem reduzida, ou nulo quando a origem não fornece uma.</summary>
    Task<byte[]?> ObterMiniaturaAsync(Foto foto, CancellationToken ct);

    /// <summary>O caminho do arquivo no computador, ou nulo quando ele está só no celular.</summary>
    string? CaminhoLocal(Foto foto) => null;

    Task CopiarAsync(Foto foto, Stream destino, CancellationToken ct);
}

public interface IServicoCelulares
{
    Task<IReadOnlyList<OrigemInfo>> ListarAsync(CancellationToken ct);

    Task<IOrigemFotos> ConectarAsync(OrigemInfo celular, CancellationToken ct);
}
