using System.Windows.Media;
using System.Windows.Media.Imaging;
using FotosCelular.App.Servicos;

namespace FotosCelular.Tests;

public class MiniaturasTests
{
    [Fact]
    public void Decodifica_e_reduz_a_imagem()
    {
        var imagem = CarregadorMiniaturas.Decodificar(Jpeg(640, 480, null));

        Assert.NotNull(imagem);
        Assert.Equal((320, 240), (imagem.PixelWidth, imagem.PixelHeight));
        Assert.True(imagem.IsFrozen);
    }

    [Fact]
    public void Gira_a_foto_tirada_em_pe()
    {
        var imagem = CarregadorMiniaturas.Decodificar(Jpeg(640, 480, 6));

        Assert.NotNull(imagem);
        Assert.Equal((240, 320), (imagem.PixelWidth, imagem.PixelHeight));
    }

    [Fact]
    public void Formato_desconhecido_fica_sem_miniatura() =>
        Assert.Null(CarregadorMiniaturas.Decodificar([1, 2, 3, 4]));

    internal static byte[] Jpeg(int largura, int altura, ushort? orientacao)
    {
        var pixels = new byte[largura * altura * 3];
        var imagem = BitmapSource.Create(largura, altura, 96, 96, PixelFormats.Rgb24, null, pixels, largura * 3);
        var metadados = new BitmapMetadata("jpg");
        if (orientacao is { } valor)
        {
            metadados.SetQuery("/app1/ifd/{ushort=274}", valor);
        }

        var codificador = new JpegBitmapEncoder();
        codificador.Frames.Add(BitmapFrame.Create(imagem, null, metadados, null));
        using var memoria = new MemoryStream();
        codificador.Save(memoria);
        return memoria.ToArray();
    }
}
