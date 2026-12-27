using FotosCelular.App.Servicos;
using FotosCelular.App.ViewModels;
using FotosCelular.Core;

namespace FotosCelular.Tests;

public sealed class ListaEFiltroTests : ComPastaTemporaria
{
    private readonly ServicoFalso _servico = new();
    private readonly PreferenciasEmMemoria _preferencias;

    public ListaEFiltroTests()
    {
        _preferencias = new PreferenciasEmMemoria(Pasta);
        var celular = new CelularFalso(new OrigemInfo("a", "Galaxy", TipoOrigem.Android));
        celular.Adicionar("dia20.jpg", [1], new DateTime(2026, 12, 20, 23, 59, 0));
        celular.Adicionar("semdata.jpg", [1, 2]);
        celular.Adicionar("dia24.jpg", [1, 2, 3], new DateTime(2026, 12, 24, 8, 0, 0));
        celular.Adicionar("dia22.jpg", [1, 2, 3, 4], new DateTime(2026, 12, 22, 12, 0, 0));
        _servico.Ligados.Add(celular);
    }

    [Fact]
    public async Task Ordena_por_data_nos_dois_sentidos_com_sem_data_no_fim()
    {
        using var vm = await AbrirAsync();
        Assert.Equal(["dia24.jpg", "dia22.jpg", "dia20.jpg", "semdata.jpg"], Nomes(vm));

        vm.MaisAntigasPrimeiro = true;

        Assert.Equal(["dia20.jpg", "dia22.jpg", "dia24.jpg", "semdata.jpg"], Nomes(vm));
        Assert.True(_preferencias.MaisAntigasPrimeiro);
    }

    [Fact]
    public async Task Lista_mostra_nomes_agrupados_por_dia_e_mantem_a_selecao()
    {
        using var vm = await AbrirAsync();
        vm.SelecionarNovasCommand.Execute(null);

        vm.MostrarComoCommand.Execute(ModoGaleria.Lista);

        Assert.Equal(4, vm.Linhas.OfType<LinhaDia>().Count());
        Assert.Equal(4, vm.Linhas.OfType<LinhaNomes>().Count());
        Assert.Empty(vm.Linhas.OfType<LinhaFotos>());
        Assert.Equal("Descarregar 4 fotos", vm.TextoBotao);
        Assert.True(_preferencias.EmLista);
    }

    [Fact]
    public async Task Busca_um_dia()
    {
        using var vm = await AbrirAsync();

        vm.Filtro = FiltroData.Dia;
        Assert.Equal(4, Nomes(vm).Count);
        vm.DataInicial = new DateTime(2026, 12, 20);

        Assert.Equal(["dia20.jpg"], Nomes(vm));
        Assert.Equal("1 de 4 fotos no Android, 1 nova", vm.Titulo);
    }

    [Theory]
    [InlineData(20, 22, new[] { "dia22.jpg", "dia20.jpg" })]
    [InlineData(22, 20, new[] { "dia22.jpg", "dia20.jpg" })]
    [InlineData(22, null, new[] { "dia24.jpg", "dia22.jpg" })]
    [InlineData(null, 20, new[] { "dia20.jpg" })]
    public async Task Busca_periodo_com_as_pontas_incluidas(int? de, int? ate, string[] esperado)
    {
        using var vm = await AbrirAsync();

        vm.Filtro = FiltroData.Periodo;
        vm.DataInicial = de is { } d ? new DateTime(2026, 12, d) : null;
        vm.DataFinal = ate is { } a ? new DateTime(2026, 12, a) : null;

        Assert.Equal(esperado, Nomes(vm));
    }

    [Fact]
    public async Task So_copia_o_que_esta_a_vista()
    {
        using var vm = await AbrirAsync();
        vm.SelecionarNovasCommand.Execute(null);

        vm.Filtro = FiltroData.Dia;
        vm.DataInicial = new DateTime(2026, 12, 22);
        Assert.Equal("Descarregar 1 foto", vm.TextoBotao);

        vm.LimparCommand.Execute(null);
        vm.SelecionarNovasCommand.Execute(null);
        await vm.DescarregarCommand.ExecuteAsync(null);

        Assert.Equal(["dia22.jpg"], Arquivos());
    }

    [Fact]
    public async Task Dia_sem_fotos_e_explicado()
    {
        using var vm = await AbrirAsync();

        vm.Filtro = FiltroData.Dia;
        vm.DataInicial = new DateTime(2026, 1, 1);
        Assert.Equal("Nenhuma foto neste dia", vm.AvisoTitulo);

        vm.Filtro = FiltroData.Todas;
        Assert.Equal("", vm.AvisoTitulo);
        Assert.Equal(4, Nomes(vm).Count);
    }

    private static List<string> Nomes(PrincipalViewModel vm) =>
        [.. vm.Linhas.OfType<LinhaDia>().SelectMany(d => d.Fotos).Select(f => f.Nome)];

    private async Task<PrincipalViewModel> AbrirAsync()
    {
        var vm = new PrincipalViewModel(_servico, new SeletorFalso(), _preferencias);
        await vm.VerificarCelularesAsync();
        return vm;
    }
}
