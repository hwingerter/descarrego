namespace FotosCelular.App.Servicos;

/// <summary>
/// O vídeo do celular precisa estar no computador para tocar. Ele é copiado para uma pasta temporária,
/// apagada quando a pessoa fecha o vídeo ou, no máximo, na próxima vez que o programa abrir.
/// </summary>
public static class VideoTemporario
{
    private static readonly string Pasta = Path.Combine(Path.GetTempPath(), "Descarrego-videos");

    /// <summary>Um caminho novo, com a mesma extensão, e a certeza de que o vídeo cabe no disco.</summary>
    public static string Reservar(string nome, long tamanho)
    {
        Directory.CreateDirectory(Pasta);
        if (new DriveInfo(Pasta).AvailableFreeSpace < tamanho)
        {
            throw new IOException("Não há espaço livre no computador para abrir este vídeo.");
        }

        return Path.Combine(Pasta, Guid.NewGuid().ToString("N") + Path.GetExtension(nome));
    }

    /// <summary>
    /// O reprodutor leva um instante para soltar o arquivo, por isso há novas tentativas.
    /// Sempre fora da thread da tela, que ficaria travada se o Windows demorasse a liberar o arquivo.
    /// </summary>
    public static Task ApagarAsync(string caminho) => Task.Run(async () =>
    {
        for (var tentativa = 0; tentativa < 20 && !Apagar(caminho); tentativa++)
        {
            await Task.Delay(300).ConfigureAwait(false);
        }
    });

    public static void ApagarSobras()
    {
        try
        {
            foreach (var arquivo in Directory.Exists(Pasta) ? Directory.GetFiles(Pasta) : [])
            {
                Apagar(arquivo); // Os que estiverem abertos em outra janela do programa não são apagados.
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Fica para a próxima vez.
        }
    }

    private static bool Apagar(string caminho)
    {
        try
        {
            File.Delete(caminho);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
