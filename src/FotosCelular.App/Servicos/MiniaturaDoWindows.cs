using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace FotosCelular.App.Servicos;

/// <summary>Miniatura e orientação de um vídeo do computador, como o Explorador de Arquivos mostra.</summary>
public static class MiniaturaDoWindows
{
    private const int Lado = 320;

    /// <summary>Um quadro do vídeo em JPEG, ou nulo quando o Windows não entende o formato.</summary>
    public static byte[]? Obter(string caminho)
    {
        var bitmap = IntPtr.Zero;
        object? item = null;
        try
        {
            if (ShellDoWindows.SHCreateItemFromParsingName(caminho, IntPtr.Zero, ShellDoWindows.IdFabricaDeImagem, out item) != 0
                || item is not ShellDoWindows.IFabricaDeImagem fabrica
                || fabrica.GetImage(new(Lado, Lado), ShellDoWindows.OpcoesDeImagem.SoMiniatura, out bitmap) != 0)
            {
                return null;
            }

            var imagem = Imaging.CreateBitmapSourceFromHBitmap(
                bitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            var codificador = new JpegBitmapEncoder { QualityLevel = 85 };
            codificador.Frames.Add(BitmapFrame.Create(imagem));
            using var memoria = new MemoryStream();
            codificador.Save(memoria);
            return memoria.ToArray();
        }
        catch (Exception ex) when (ex is COMException or ArgumentException or NotSupportedException or IOException)
        {
            return null; // Miniatura é opcional: a tela mostra o nome do arquivo no lugar.
        }
        finally
        {
            Soltar(item);
            if (bitmap != IntPtr.Zero)
            {
                ShellDoWindows.DeleteObject(bitmap);
            }
        }
    }

    /// <summary>Graus que faltam girar: o celular grava deitado e só anota que estava em pé.</summary>
    public static int Orientacao(string caminho)
    {
        object? item = null;
        try
        {
            if (ShellDoWindows.SHGetPropertyStoreFromParsingName(
                    caminho, IntPtr.Zero, 0, ShellDoWindows.IdPropriedades, out item) != 0
                || item is not ShellDoWindows.IPropriedades propriedades
                || propriedades.GetValue(ShellDoWindows.OrientacaoDoVideo, out var valor) != 0)
            {
                return 0;
            }

            var graus = valor.Tipo == ShellDoWindows.ValorPropriedade.InteiroSemSinal ? (int)valor.Numero : 0;
            _ = ShellDoWindows.PropVariantClear(ref valor);
            return graus is 90 or 180 or 270 ? graus : 0;
        }
        catch (COMException)
        {
            return 0;
        }
        finally
        {
            Soltar(item);
        }
    }

    /// <summary>Sem isto, o Windows manteria o arquivo aberto até a memória ser recolhida.</summary>
    private static void Soltar(object? item)
    {
        if (item is not null)
        {
            Marshal.FinalReleaseComObject(item);
        }
    }
}
