using FotosCelular.Core;

namespace FotosCelular.Dispositivos;

/// <summary>Reconhece o tipo de aparelho pelo identificador USB que o Windows fornece.</summary>
public static class IdentificadorUsb
{
    private const string PrefixoUsb = @"\\?\usb#";
    private const string FabricanteApple = "vid_05ac";

    /// <summary>Nulo para o que não é celular, como pen drives, que o Windows expõe por outro caminho.</summary>
    public static TipoOrigem? Tipo(string idDispositivo)
    {
        if (!idDispositivo.StartsWith(PrefixoUsb, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return idDispositivo.Contains(FabricanteApple, StringComparison.OrdinalIgnoreCase)
            ? TipoOrigem.IPhone
            : TipoOrigem.Android;
    }
}
