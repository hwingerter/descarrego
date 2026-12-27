namespace FotosCelular.Core;

/// <summary>
/// Repassa a gravação para outro fluxo e informa quantos bytes já passaram, no máximo uma vez por megabyte.
/// Sem isso, a cópia de um vídeo grande pareceria parada até o fim.
/// </summary>
public sealed class AndamentoStream(Stream destino, Action<long> aoGravar) : Stream
{
    private const long Intervalo = 1024 * 1024;

    private long _gravados;
    private long _informados;

    public override bool CanRead => false;

    public override bool CanSeek => false;

    public override bool CanWrite => true;

    public override long Length => destino.Length;

    public override long Position
    {
        get => destino.Position;
        set => throw new NotSupportedException();
    }

    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

    public override void Write(ReadOnlySpan<byte> buffer)
    {
        destino.Write(buffer);
        Somar(buffer.Length);
    }

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        await destino.WriteAsync(buffer, cancellationToken).ConfigureAwait(false);
        Somar(buffer.Length);
    }

    public override void Flush() => destino.Flush();

    public override Task FlushAsync(CancellationToken cancellationToken) => destino.FlushAsync(cancellationToken);

    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    private void Somar(int quantidade)
    {
        _gravados += quantidade;
        if (_gravados - _informados >= Intervalo)
        {
            _informados = _gravados;
            aoGravar(_gravados);
        }
    }
}
