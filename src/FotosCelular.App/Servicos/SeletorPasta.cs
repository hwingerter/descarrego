using Microsoft.Win32;

namespace FotosCelular.App.Servicos;

public interface ISeletorPasta
{
    /// <summary>Abre a escolha de pasta do Windows; nulo se a pessoa desistir.</summary>
    string? Escolher(string titulo, string? atual);
}

public sealed class SeletorPastaWindows : ISeletorPasta
{
    public string? Escolher(string titulo, string? atual)
    {
        var dialogo = new OpenFolderDialog { Title = titulo };
        if (Directory.Exists(atual))
        {
            dialogo.InitialDirectory = atual;
        }

        return dialogo.ShowDialog() == true ? dialogo.FolderName : null;
    }
}
