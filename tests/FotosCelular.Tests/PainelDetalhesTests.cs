using FotosCelular.App.Servicos;
using FotosCelular.App.ViewModels;
using FotosCelular.Core;

namespace FotosCelular.Tests;

public sealed class PainelDetalhesTests : ComPastaTemporaria
{
    private static readonly DateTime Dia24 = new(2026, 12, 24);

    private readonly ServicoFalso _servico = new();
    private readonly CelularFalso _celular = new(new OrigemInfo("a", "Galaxy", TipoOrigem.Android));

    public PainelDetalhesTests()
    {
        _celular.Adicionar("a.jpg", new byte[2_340_000], Dia24.AddHours(21).AddMinutes(5));
        _celular.Adicionar("b.jpg", [1, 2], Dia24.AddHours(8));
        _celular.Adicionar("c.jpg", [1, 2, 3], new DateTime(2026, 12, 20, 9, 0, 0));
        _celular.Adicionar("semdata.jpg", [1]);
        _servico.Ligados.Add(_celular);
    }

    [Fact]
    public void Dia_da_semana_aparece_abreviado()
    {
        var segunda = new DateTime(2026, 12, 21);
        var linhas = Enumerable.Range(0, 7)
            .Select(i => new DataDaLista(FiltroData.Dia, segunda.AddDays(i), "data", "1", "1 foto")).ToList();

        Assert.Equal(["seg", "ter", "qua", "qui", "sex", "sáb", "dom"], linhas.Select(l => l.DiaDaSemana));
        Assert.Equal("data, segunda-feira, 1 foto", linhas[0].ToString());
        Assert.Equal("", new DataDaLista(FiltroData.SemData, null, "Sem data", "1", "1 foto").DiaDaSemana);
    }

    [Fact]
    public async Task Painel_de_datas_conta_as_fotos_de_cada_dia()
    {
        using var vm = await AbrirAsync();

        Assert.Equal(
            ["Todas as datas 4", "24/12/2026 2", "20/12/2026 1", "Sem data 1"],
            vm.Datas.Select(d => $"{d.Nome} {d.Quantidade}"));
        Assert.Equal("Todas as datas", vm.DataEscolhida?.Nome);

        vm.MaisAntigasPrimeiro = true;
        Assert.Equal(["Todas as datas", "20/12/2026", "24/12/2026", "Sem data"], vm.Datas.Select(d => d.Nome));
    }

    [Fact]
    public async Task Escolher_uma_data_filtra_a_galeria()
    {
        using var vm = await AbrirAsync();

        vm.DataEscolhida = vm.Datas[1];
        Assert.Equal(["a.jpg", "b.jpg"], Nomes(vm));

        vm.DataEscolhida = vm.Datas[3];
        Assert.Equal(["semdata.jpg"], Nomes(vm));

        vm.DataEscolhida = null;
        Assert.Equal("Sem data", vm.DataEscolhida?.Nome);

        vm.DataEscolhida = vm.Datas[0];
        Assert.Equal(4, Nomes(vm).Count);
    }

    [Fact]
    public async Task Trocar_a_busca_preserva_a_selecao_do_que_continua_a_vista()
    {
        using var vm = await AbrirAsync();
        vm.DataEscolhida = vm.Datas[2];
        vm.DataEscolhida = vm.Datas[0];
        vm.SelecionarNovasCommand.Execute(null);

        vm.DataEscolhida = vm.Datas[1];
        Assert.Equal("Descarregar 2 fotos", vm.TextoBotao);

        vm.BuscarPeriodoCommand.Execute(null);
        Assert.Equal("Descarregar 2 fotos", vm.TextoBotao);
    }

    [Fact]
    public async Task Periodo_parte_do_dia_escolhido_e_desmarca_o_painel()
    {
        using var vm = await AbrirAsync();
        vm.DataEscolhida = vm.Datas[1];

        vm.BuscarPeriodoCommand.Execute(null);

        Assert.True(vm.PedeFim);
        Assert.Null(vm.DataEscolhida);
        Assert.Equal((Dia24, Dia24), (vm.DataInicial, vm.DataFinal));
        vm.DataInicial = new DateTime(2026, 12, 20);
        Assert.Equal(["a.jpg", "b.jpg", "c.jpg"], Nomes(vm));
    }

    [Fact]
    public async Task Dia_que_sumiu_volta_para_todas_as_datas()
    {
        using var vm = await AbrirAsync();
        vm.DataEscolhida = vm.Datas[2];
        _celular.Remover("c.jpg");

        await vm.AtualizarCommand.ExecuteAsync(null);

        Assert.Equal("Todas as datas", vm.DataEscolhida?.Nome);
        Assert.Equal(3, Nomes(vm).Count);
    }

    [Fact]
    public async Task Detalhes_mostram_os_dados_da_foto()
    {
        using var vm = await AbrirAsync();

        var foto = vm.Detalhada!;
        Assert.Equal(
            ("a.jpg", "24/12/2026", "21:05", "2,3 MB", "Nova"),
            (foto.Nome, foto.DataTexto, foto.HoraTexto, foto.TamanhoTexto, foto.Situacao));

        foto.Selecionada = true;
        await vm.DescarregarCommand.ExecuteAsync(null);
        Assert.Equal("Já no computador", foto.Situacao);

        vm.DataEscolhida = vm.Datas[3];
        Assert.Equal(("Sem data", "Sem hora", "1 KB"),
            (vm.Detalhada!.DataTexto, vm.Detalhada.HoraTexto, vm.Detalhada.TamanhoTexto));
        Assert.False(foto.EmDetalhe);
        Assert.True(vm.Detalhada.EmDetalhe);
    }

    [Fact]
    public async Task Detalhes_acompanham_a_foto_ampliada_e_somem_sem_fotos()
    {
        using var vm = await AbrirAsync();
        vm.AmpliarCommand.Execute(vm.Detalhada);
        vm.Ampliada!.ProximaCommand.Execute(null);
        vm.Ampliada.AlternarSelecaoCommand.Execute(null);
        vm.Ampliada.FecharCommand.Execute(null);

        Assert.Equal("b.jpg", vm.Detalhada?.Nome);
        Assert.Equal("Descarregar 1 foto", vm.TextoBotao);

        _servico.Ligados.Clear();
        await vm.VerificarCelularesAsync();
        Assert.Null(vm.Detalhada);
        Assert.Empty(vm.Datas);
    }

    private static List<string> Nomes(PrincipalViewModel vm) =>
        [.. vm.Linhas.OfType<LinhaDia>().SelectMany(d => d.Fotos).Select(f => f.Nome)];

    private async Task<PrincipalViewModel> AbrirAsync()
    {
        var vm = new PrincipalViewModel(_servico, new SeletorFalso(), new PreferenciasEmMemoria(Pasta));
        await vm.VerificarCelularesAsync();
        return vm;
    }
}
