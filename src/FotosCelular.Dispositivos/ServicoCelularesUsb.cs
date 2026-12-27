using FotosCelular.Core;
using MediaDevices;

namespace FotosCelular.Dispositivos;

/// <summary>Encontra celulares ligados por USB, pela API Windows Portable Devices (MTP/PTP).</summary>
public sealed class ServicoCelularesUsb : IServicoCelulares
{
    public Task<IReadOnlyList<OrigemInfo>> ListarAsync(CancellationToken ct) => Task.Run<IReadOnlyList<OrigemInfo>>(Listar, ct);

    public Task<IOrigemFotos> ConectarAsync(OrigemInfo celular, CancellationToken ct) =>
        Task.Run<IOrigemFotos>(() => Conectar(celular), ct);

    private static List<OrigemInfo> Listar()
    {
        var celulares = new List<OrigemInfo>();
        foreach (var dispositivo in Dispositivos())
        {
            using (dispositivo)
            {
                if (IdentificadorUsb.Tipo(dispositivo.DeviceId) is { } tipo)
                {
                    celulares.Add(new OrigemInfo(dispositivo.DeviceId, Nome(dispositivo, tipo), tipo));
                }
            }
        }

        return celulares;
    }

    private static CelularUsb Conectar(OrigemInfo celular)
    {
        MediaDevice? encontrado = null;
        foreach (var dispositivo in Dispositivos())
        {
            if (encontrado is null && dispositivo.DeviceId == celular.Id)
            {
                encontrado = dispositivo;
            }
            else
            {
                dispositivo.Dispose();
            }
        }

        if (encontrado is null)
        {
            throw new CelularDesconectadoException();
        }

        try
        {
            // Pede ao Windows acesso somente de leitura.
            encontrado.Connect(MediaDeviceAccess.GenericRead);
            return new CelularUsb(encontrado, celular);
        }
        catch
        {
            encontrado.Dispose();
            throw;
        }
    }

    private static IEnumerable<MediaDevice> Dispositivos() => MediaDeviceManager.Instance?.GetDevices() ?? [];

    private static string Nome(MediaDevice dispositivo, TipoOrigem tipo)
    {
        var nome = string.IsNullOrWhiteSpace(dispositivo.FriendlyName)
            ? dispositivo.Description
            : dispositivo.FriendlyName;
        var padrao = tipo == TipoOrigem.IPhone ? "iPhone" : "Android";
        return string.IsNullOrWhiteSpace(nome) ? padrao : nome;
    }
}
