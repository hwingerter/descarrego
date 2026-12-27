namespace FotosCelular.Core;

public enum SituacaoCopia
{
    Copiada,
    JaExistia,
    Falhou,
}

public sealed record ResultadoCopia(Foto Foto, SituacaoCopia Situacao, string? Erro = null);

public sealed record ProgressoCopia(int Concluidas, int Total, ResultadoCopia Ultimo);

/// <summary>Copia fotos e vídeos da origem para uma pasta, sem nunca sobrescrever o que já está nela.</summary>
public static class Descarregador
{
    /// <param name="progresso">Avisado a cada arquivo concluído.</param>
    /// <param name="bytes">Avisado do total de bytes já tratados, inclusive no meio de um arquivo.</param>
    public static async Task<IReadOnlyList<ResultadoCopia>> DescarregarAsync(
        IOrigemFotos origem,
        IReadOnlyList<Foto> fotos,
        string pasta,
        IProgress<ProgressoCopia>? progresso,
        IProgress<long>? bytes,
        CancellationToken ct)
    {
        Directory.CreateDirectory(pasta);
        var indice = IndicePasta.Ler(pasta);
        VerificarEspaco(pasta, fotos.Where(f => !indice.Contem(f)).Sum(f => f.Tamanho));

        var anteriores = 0L;
        var resultados = new List<ResultadoCopia>(fotos.Count);
        foreach (var foto in fotos)
        {
            ct.ThrowIfCancellationRequested();
            var resultado = await CopiarUmaAsync(
                origem, foto, pasta, indice, gravados => bytes?.Report(anteriores + gravados), ct).ConfigureAwait(false);
            resultados.Add(resultado);
            anteriores += foto.Tamanho;
            bytes?.Report(anteriores);
            progresso?.Report(new ProgressoCopia(resultados.Count, fotos.Count, resultado));

            if (resultado.Situacao == SituacaoCopia.Falhou && !origem.Responde())
            {
                throw origem.Info.Tipo == TipoOrigem.Computador
                    ? new DirectoryNotFoundException("A pasta de origem não está mais disponível.")
                    : new CelularDesconectadoException();
            }
        }

        return resultados;
    }

    private static async Task<ResultadoCopia> CopiarUmaAsync(
        IOrigemFotos origem, Foto foto, string pasta, IndicePasta indice, Action<long> aoGravar, CancellationToken ct)
    {
        if (indice.Contem(foto))
        {
            return new ResultadoCopia(foto, SituacaoCopia.JaExistia);
        }

        // Grava com nome provisório: uma cópia interrompida nunca fica com cara de foto pronta.
        var provisorio = Path.Combine(pasta, $".{Guid.NewGuid():N}.parcial");
        try
        {
            long gravados;
            var saida = new FileStream(
                provisorio, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16, useAsync: true);
            await using (saida.ConfigureAwait(false))
            {
                await origem.CopiarAsync(foto, new AndamentoStream(saida, aoGravar), ct).ConfigureAwait(false);
                await saida.FlushAsync(ct).ConfigureAwait(false);
                gravados = saida.Length;
            }

            if (gravados != foto.Tamanho)
            {
                return new ResultadoCopia(
                    foto,
                    SituacaoCopia.Falhou,
                    $"a cópia veio com {gravados} bytes em vez de {foto.Tamanho} e foi descartada");
            }

            if (foto.Data is { } data)
            {
                File.SetLastWriteTime(provisorio, data);
            }

            var nome = ArquivosDeImagem.NomeSeguro(foto.Nome);
            MoverSemSobrescrever(provisorio, pasta, nome);
            indice.Adicionar(nome, foto.Tamanho);
            return new ResultadoCopia(foto, SituacaoCopia.Copiada);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Uma foto com problema não impede as demais; o motivo vai para o resultado.
            return new ResultadoCopia(foto, SituacaoCopia.Falhou, ex.Message);
        }
        finally
        {
            ApagarProvisorio(provisorio);
        }
    }

    private static void MoverSemSobrescrever(string provisorio, string pasta, string nome)
    {
        var semExtensao = Path.GetFileNameWithoutExtension(nome);
        var extensao = Path.GetExtension(nome);
        for (var n = 1; ; n++)
        {
            var destino = Path.Combine(pasta, n == 1 ? nome : $"{semExtensao} ({n}){extensao}");
            if (Path.Exists(destino))
            {
                continue;
            }

            try
            {
                File.Move(provisorio, destino, overwrite: false);
                return;
            }
            catch (IOException) when (Path.Exists(destino))
            {
                // Outro programa criou o arquivo neste instante: tenta o próximo número.
            }
        }
    }

    private static void ApagarProvisorio(string caminho)
    {
        try
        {
            File.Delete(caminho);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Sobra apenas um arquivo ".parcial", que não se confunde com foto.
        }
    }

    private static void VerificarEspaco(string pasta, long necessario)
    {
        long livre;
        try
        {
            livre = new DriveInfo(Path.GetFullPath(pasta)).AvailableFreeSpace;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            return; // Pastas de rede não informam o espaço por aqui.
        }

        if (necessario > livre)
        {
            throw new IOException("Não há espaço livre suficiente na pasta escolhida.");
        }
    }
}
