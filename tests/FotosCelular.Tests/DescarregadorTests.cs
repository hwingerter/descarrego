using FotosCelular.Core;

namespace FotosCelular.Tests;

public sealed class DescarregadorTests : ComPastaTemporaria
{
    private readonly CelularFalso _celular = new(new OrigemInfo("a", "Teste", TipoOrigem.Android));

    [Fact]
    public async Task Copia_o_conteudo_e_mantem_a_data_da_foto()
    {
        var data = new DateTime(2026, 12, 24, 21, 9, 0);
        var foto = _celular.Adicionar("a.jpg", [1, 2, 3], data);

        var resultado = await Descarregar(foto);

        Assert.Equal(SituacaoCopia.Copiada, Assert.Single(resultado).Situacao);
        var caminho = Path.Combine(Pasta, "a.jpg");
        Assert.Equal([1, 2, 3], File.ReadAllBytes(caminho));
        Assert.Equal(data, File.GetLastWriteTime(caminho));
    }

    [Fact]
    public async Task Nao_sobrescreve_outro_arquivo_de_mesmo_nome()
    {
        File.WriteAllBytes(Path.Combine(Pasta, "a.jpg"), [9]);
        var foto = _celular.Adicionar("a.jpg", [1, 2, 3]);

        await Descarregar(foto);

        Assert.Equal([9], File.ReadAllBytes(Path.Combine(Pasta, "a.jpg")));
        Assert.Equal([1, 2, 3], File.ReadAllBytes(Path.Combine(Pasta, "a (2).jpg")));
        Assert.True(IndicePasta.Ler(Pasta).Contem(foto));
    }

    [Fact]
    public async Task Nao_copia_de_novo_o_que_ja_esta_na_pasta()
    {
        var foto = _celular.Adicionar("a.jpg", [1, 2, 3]);
        await Descarregar(foto);

        var resultado = await Descarregar(foto);

        Assert.Equal(SituacaoCopia.JaExistia, Assert.Single(resultado).Situacao);
        Assert.Equal(["a.jpg"], Arquivos());
    }

    [Fact]
    public async Task Erro_em_uma_foto_nao_impede_as_outras_nem_deixa_restos()
    {
        var ruim = _celular.Adicionar("ruim.jpg", [1]);
        var boa = _celular.Adicionar("boa.jpg", [2]);
        _celular.AntesDeCopiar = (f, destino) =>
        {
            if (f == ruim)
            {
                destino.WriteByte(1);
                throw new IOException("falha de leitura");
            }
        };

        var resultado = await Descarregar(ruim, boa);

        Assert.Equal([SituacaoCopia.Falhou, SituacaoCopia.Copiada], resultado.Select(r => r.Situacao));
        Assert.Equal("falha de leitura", resultado[0].Erro);
        Assert.Equal(["boa.jpg"], Arquivos());
    }

    [Fact]
    public async Task Descarta_copia_incompleta()
    {
        var foto = _celular.Adicionar("a.jpg", [1, 2, 3], tamanho: 10);

        var resultado = await Descarregar(foto);

        Assert.Equal(SituacaoCopia.Falhou, Assert.Single(resultado).Situacao);
        Assert.Empty(Arquivos());
    }

    [Fact]
    public async Task Para_quando_o_celular_e_desconectado()
    {
        var fotos = new[] { _celular.Adicionar("a.jpg", [1]), _celular.Adicionar("b.jpg", [2]) };
        var tentativas = 0;
        _celular.AntesDeCopiar = (_, _) =>
        {
            tentativas++;
            _celular.Ligado = false;
            throw new IOException("sem resposta");
        };

        await Assert.ThrowsAsync<CelularDesconectadoException>(() => Descarregar(fotos));

        Assert.Equal(1, tentativas);
        Assert.Empty(Arquivos());
    }

    [Fact]
    public async Task Cancelar_mantem_as_prontas_e_remove_a_que_estava_no_meio()
    {
        using var cancelamento = new CancellationTokenSource();
        var a = _celular.Adicionar("a.jpg", [1]);
        var b = _celular.Adicionar("b.jpg", [2]);
        _celular.AntesDeCopiar = (f, _) =>
        {
            if (f == b)
            {
                cancelamento.Cancel();
            }
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Descarregador.DescarregarAsync(_celular, [a, b], Pasta, null, null, cancelamento.Token));

        Assert.Equal(["a.jpg"], Arquivos());
    }

    [Fact]
    public async Task Nome_vindo_do_celular_nao_escapa_da_pasta()
    {
        var foto = _celular.Adicionar(@"..\..\fora.jpg", [1]);

        await Descarregar(foto);

        Assert.Equal([".._.._fora.jpg"], Arquivos());
    }

    private Task<IReadOnlyList<ResultadoCopia>> Descarregar(params Foto[] fotos) =>
        Descarregador.DescarregarAsync(_celular, fotos, Pasta, null, null, CancellationToken.None);
}
