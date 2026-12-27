namespace FotosCelular.App.Servicos;

/// <summary>Guarda os erros não previstos em %LOCALAPPDATA%\FotosCelular\erros.log.</summary>
public static class RegistroDeErros
{
    /// <summary>Devolve o caminho do registro, ou nulo se não foi possível gravar.</summary>
    public static string? Gravar(Exception erro)
    {
        try
        {
            var pasta = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FotosCelular");
            Directory.CreateDirectory(pasta);
            var arquivo = Path.Combine(pasta, "erros.log");
            File.AppendAllText(arquivo, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}{Environment.NewLine}{erro}{Environment.NewLine}{Environment.NewLine}");
            return arquivo;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
