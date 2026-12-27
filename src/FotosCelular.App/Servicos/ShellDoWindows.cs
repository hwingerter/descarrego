using System.Runtime.InteropServices;

namespace FotosCelular.App.Servicos;

/// <summary>O pouco que se usa do Explorador de Arquivos do Windows: miniatura e orientação de um vídeo.</summary>
internal static class ShellDoWindows
{
    public static readonly Guid IdFabricaDeImagem = new("bcc18b79-ba16-442f-80c4-8a59c30c463b");
    public static readonly Guid IdPropriedades = new("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99");

    /// <summary>System.Video.Orientation: quantos graus girar para a imagem ficar em pé.</summary>
    public static readonly ChavePropriedade OrientacaoDoVideo =
        new(new Guid("64440491-4c8b-11d1-8b70-080036b11a03"), 99);

    [Flags]
    public enum OpcoesDeImagem
    {
        /// <summary>Só a miniatura de verdade; sem ela, falha em vez de devolver o ícone do programa.</summary>
        SoMiniatura = 0x8,
    }

    [ComImport]
    [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IFabricaDeImagem
    {
        [PreserveSig]
        int GetImage(Tamanho tamanho, OpcoesDeImagem opcoes, out IntPtr bitmap);
    }

    [ComImport]
    [Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPropriedades
    {
        [PreserveSig]
        int GetCount(out uint quantidade);

        [PreserveSig]
        int GetAt(uint indice, out ChavePropriedade chave);

        [PreserveSig]
        int GetValue(in ChavePropriedade chave, out ValorPropriedade valor);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    public static extern int SHCreateItemFromParsingName(
        string caminho, IntPtr contexto, in Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object? item);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    public static extern int SHGetPropertyStoreFromParsingName(
        string caminho, IntPtr contexto, int opcoes, in Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object? item);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool DeleteObject(IntPtr objeto);

    [DllImport("ole32.dll", ExactSpelling = true)]
    public static extern int PropVariantClear(ref ValorPropriedade valor);

    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct Tamanho(int Largura, int Altura);

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public readonly record struct ChavePropriedade(Guid Formato, uint Id);

    /// <summary>PROPVARIANT: aqui só interessa o número inteiro sem sinal (VT_UI4).</summary>
    [StructLayout(LayoutKind.Explicit, Size = 24)]
    public struct ValorPropriedade
    {
        public const ushort InteiroSemSinal = 19;

        [FieldOffset(0)]
        public ushort Tipo;

        [FieldOffset(8)]
        public uint Numero;
    }
}
