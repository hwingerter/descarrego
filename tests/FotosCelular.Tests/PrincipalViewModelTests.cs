using FotosCelular.App.Servicos;
using FotosCelular.App.ViewModels;
using FotosCelular.Core;

namespace FotosCelular.Tests;

public sealed class PrincipalViewModelTests : ComPastaTemporaria
{
    private static readonly DateTime Dia24 = new(2026, 12, 24, 21, 0, 0);
    private static readonly DateTime Dia20 = new(2026, 12, 20, 10, 0, 0);

    private readonly ServicoFalso _servico = new();
    private readonly CelularFalso _android = new(new OrigemInfo("a", "Galaxy", TipoOrigem.Android));
    private readonly CelularFalso _iphone = new(new OrigemInfo("i", "iPhone", TipoOrigem.IPhone));

    public PrincipalViewModelTests()
    {
        _android.Adicionar("a.jpg", [1], Dia20);
        _android.Adicionar("b.jpg", [1, 2], Dia24);
        _android.Adicionar("c.jpg", [1, 2, 3], Dia24.AddHours(-1));
        _iphone.Adicionar("IMG_1.HEIC", [1], Dia24);
    }

    [Fact]
    public async Task Sem_celular_orienta_a_pessoa()
    {
        using var vm = await AbrirAsync();

        Assert.Equal("Ligue o Android pelo cabo USB", vm.AvisoTitulo);
        Assert.False(vm.DescarregarCommand.CanExecute(null));
    }

    [Fact]
    public async Task Agrupa_por_dia_do_mais_novo_para_o_mais_antigo()
    {
        using var vm = await AbrirAsync(_android);

        Assert.Equal([["b.jpg", "c.jpg"], ["a.jpg"]], Dias(vm).Select(d => d.Fotos.Select(f => f.Nome)));
        Assert.Equal("3 fotos no Android, 3 novas", vm.Titulo);
    }

    [Fact]
    public async Task So_com_iphone_ligado_abre_o_iphone()
    {
        using var vm = await AbrirAsync(_iphone);

        Assert.Equal(TipoOrigem.IPhone, vm.Tipo);
        Assert.Equal("1 foto no iPhone, 1 nova", vm.Titulo);
    }

    [Fact]
    public async Task Seleciona_e_desmarca_o_dia_inteiro()
    {
        using var vm = await AbrirAsync(_android);
        var dia = Dias(vm)[0];

        vm.AlternarDiaCommand.Execute(dia);
        Assert.Equal("Descarregar 2 fotos", vm.TextoBotao);
        Assert.Equal("Desmarcar o dia", dia.TextoAcao);

        vm.AlternarDiaCommand.Execute(dia);
        Assert.Equal("Nenhuma foto selecionada", vm.Resumo);
    }

    [Fact]
    public async Task Descarrega_as_selecionadas_e_marca_como_no_computador()
    {
        using var vm = await AbrirAsync(_android);
        vm.AlternarDiaCommand.Execute(Dias(vm)[0]);

        await vm.DescarregarCommand.ExecuteAsync(null);

        Assert.Equal(["b.jpg", "c.jpg"], Arquivos());
        Assert.StartsWith("2 fotos copiadas para ", vm.Nota, StringComparison.Ordinal);
        Assert.Equal("3 fotos no Android, 1 nova", vm.Titulo);
        Assert.Equal(100, vm.Percentual);

        vm.SoNovas = true;
        Assert.Equal("a.jpg", Assert.Single(Assert.Single(Dias(vm)).Fotos).Nome);
    }

    [Fact]
    public async Task Foto_com_erro_continua_selecionada_para_nova_tentativa()
    {
        _android.AntesDeCopiar = (f, _) =>
        {
            if (f.Nome == "b.jpg")
            {
                throw new IOException("falha");
            }
        };
        using var vm = await AbrirAsync(_android);
        vm.SelecionarNovasCommand.Execute(null);

        await vm.DescarregarCommand.ExecuteAsync(null);

        Assert.Equal(["a.jpg", "c.jpg"], Arquivos());
        Assert.Equal("Descarregar 1 foto", vm.TextoBotao);
        Assert.Contains("1 não pôde ser copiada (b.jpg: falha)", vm.Nota, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Retirar_o_cabo_limpa_a_galeria_e_religar_le_de_novo()
    {
        using var vm = await AbrirAsync(_android);

        _servico.Ligados.Clear();
        await vm.VerificarCelularesAsync();
        Assert.Empty(vm.Linhas);
        Assert.True(_android.Descartado);

        _servico.Ligados.Add(_android);
        await vm.VerificarCelularesAsync();
        Assert.NotEmpty(vm.Linhas);
    }

    [Fact]
    public async Task Celular_lento_para_conectar_nao_e_aberto_duas_vezes()
    {
        var conexao = new TaskCompletionSource();
        _servico.Espera = conexao.Task;
        _servico.Ligados.Add(_android);
        using var vm = new PrincipalViewModel(_servico, new SeletorFalso(), new PreferenciasEmMemoria(Pasta));

        var primeira = vm.VerificarCelularesAsync();
        var segunda = vm.VerificarCelularesAsync();
        await segunda;
        conexao.SetResult();
        await primeira;

        Assert.Equal(1, _servico.Conexoes);
        Assert.NotEmpty(vm.Linhas);
    }

    [Fact]
    public async Task Botao_do_dia_aceita_linha_reaproveitada_pela_rolagem()
    {
        using var vm = await AbrirAsync(_android);
        var fileira = vm.Linhas.OfType<LinhaFotos>().First();

        Assert.True(vm.AlternarDiaCommand.CanExecute(fileira));
        vm.AlternarDiaCommand.Execute(fileira);

        Assert.Equal("Nenhuma foto selecionada", vm.Resumo);
    }

    [Fact]
    public async Task Recusa_pasta_incompleta()
    {
        using var vm = await AbrirAsync(_android);
        vm.SelecionarNovasCommand.Execute(null);
        vm.Pasta = "Fotos";

        await vm.DescarregarCommand.ExecuteAsync(null);

        Assert.StartsWith("Informe a pasta completa", vm.Nota, StringComparison.Ordinal);
    }

    private static List<LinhaDia> Dias(PrincipalViewModel vm) => [.. vm.Linhas.OfType<LinhaDia>()];

    private async Task<PrincipalViewModel> AbrirAsync(params CelularFalso[] ligados)
    {
        _servico.Ligados.AddRange(ligados);
        var vm = new PrincipalViewModel(_servico, new SeletorFalso(), new PreferenciasEmMemoria(Pasta));
        await vm.VerificarCelularesAsync();
        return vm;
    }
}
