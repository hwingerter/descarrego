using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FotosCelular.App.ViewModels;
using FotosCelular.Core;

namespace FotosCelular.App.Servicos;

/// <summary>
/// Busca miniaturas no celular, uma por vez, começando pelas pedidas por último (as que estão na tela).
/// Todos os métodos devem ser chamados na thread da tela.
/// </summary>
public sealed class CarregadorMiniaturas : IDisposable
{
    private const int MaximoNaFila = 150;
    private const int MaximoNaMemoria = 600;
    private const int LarguraPixels = 320;

    private readonly LinkedList<FotoViewModel> _fila = new();
    private readonly Queue<FotoViewModel> _carregadas = new();
    private IOrigemFotos? _celular;
    private CancellationTokenSource? _cancelamento;
    private bool _trabalhando;

    public void Iniciar(IOrigemFotos celular)
    {
        Parar();
        _celular = celular;
        _cancelamento = new CancellationTokenSource();
        _trabalhando = false;
    }

    public void Parar()
    {
        _cancelamento?.Cancel();
        _cancelamento = null;
        _celular = null;
        _fila.Clear();
        _carregadas.Clear();
    }

    public void Dispose() => Parar();

    public void Pedir(FotoViewModel foto)
    {
        if (_celular is null || _cancelamento is null)
        {
            return;
        }

        _fila.AddLast(foto);
        if (_fila.Count > MaximoNaFila)
        {
            // Pedido antigo: a foto já rolou para fora da tela.
            _fila.First!.Value.DescartarMiniatura();
            _fila.RemoveFirst();
        }

        if (!_trabalhando)
        {
            _trabalhando = true;
            _ = TrabalharAsync(_celular, _cancelamento.Token);
        }
    }

    public static BitmapSource? Decodificar(byte[] dados, int larguraMaxima = LarguraPixels)
    {
        try
        {
            using var memoria = new MemoryStream(dados);
            var quadro = BitmapFrame.Create(memoria, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            var angulo = Angulo(quadro);

            var imagem = new BitmapImage();
            imagem.BeginInit();
            imagem.CacheOption = BitmapCacheOption.OnLoad;
            imagem.StreamSource = new MemoryStream(dados);
            if (quadro.PixelWidth > larguraMaxima)
            {
                imagem.DecodePixelWidth = larguraMaxima;
            }

            imagem.EndInit();
            BitmapSource final = angulo == 0 ? imagem : new TransformedBitmap(imagem, new RotateTransform(angulo));
            final.Freeze();
            return final;
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or ArgumentException or COMException)
        {
            return null; // Formato sem suporte no Windows, como HEIC sem o codec: a tela mostra o nome.
        }
    }

    private static double Angulo(BitmapFrame quadro)
    {
        try
        {
            return (quadro.Metadata as BitmapMetadata)?.GetQuery("System.Photo.Orientation") switch
            {
                (ushort)3 => 180,
                (ushort)6 => 90,
                (ushort)8 => 270,
                _ => 0,
            };
        }
        catch (Exception)
        {
            return 0; // Imagem sem metadados.
        }
    }

    private async Task TrabalharAsync(IOrigemFotos celular, CancellationToken ct)
    {
        try
        {
            // Deixa a tela terminar de pedir as fotos visíveis antes de começar.
            await Task.Yield();
            while (!ct.IsCancellationRequested && _fila.Last is { } ultimo)
            {
                _fila.RemoveLast();
                var foto = ultimo.Value;
                var imagem = await Task.Run(
                    async () => await celular.ObterMiniaturaAsync(foto.Foto, ct).ConfigureAwait(false) is { } dados
                        ? Decodificar(dados)
                        : null,
                    ct);
                ct.ThrowIfCancellationRequested();
                if (imagem is not null)
                {
                    foto.ReceberMiniatura(imagem);
                    Guardar(foto);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Celular trocado ou retirado.
        }
        catch (Exception)
        {
            // Aparelho deixou de responder: a verificação periódica avisa a pessoa.
        }
        finally
        {
            if (!ct.IsCancellationRequested)
            {
                _trabalhando = false;
            }
        }
    }

    private void Guardar(FotoViewModel foto)
    {
        _carregadas.Enqueue(foto);
        if (_carregadas.Count > MaximoNaMemoria)
        {
            _carregadas.Dequeue().DescartarMiniatura();
        }
    }
}
