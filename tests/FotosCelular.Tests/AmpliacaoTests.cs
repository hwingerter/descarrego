using FotosCelular.App.Servicos;
using FotosCelular.App.ViewModels;
using FotosCelular.Core;

namespace FotosCelular.Tests;

public sealed class AmpliacaoTests : ComPastaTemporaria
{
    private readonly ServicoFalso _servico = new();
    private readonly CelularFalso _celular = new(new OrigemInfo("a", "Galaxy", TipoOrigem.Android));

    public AmpliacaoTests()
    {
        var dia = new DateTime(2026, 12, 24, 21, 0, 0);
        _celular.Adicionar("a.jpg", MiniaturasTests.Jpeg(640, 480, null), dia);
        _celular.Adicionar("b.jpg", MiniaturasTests.Jpeg(640, 480, null), dia.AddHours(-1));
        _celular.Adicionar("c.heic", [1, 2, 3], dia.AddDays(-1));
        _servico.Ligados.Add(_celular);
    }

    [Fact]
    public async Task Mostra_a_foto_inteira_e_nao_a_miniatura()
    {
        using var vm = await AbrirAsync("a.jpg");

        await vm.Ampliada!.Leitura;

        Assert.Equal(640, vm.Ampliada.Imagem?.PixelWidth);
        Assert.Equal("", vm.Ampliada.Aviso);
        Assert.Equal("1 de 3", vm.Ampliada.Posicao);
    }

    [Fact]
    public async Task Passa_pelas_fotos_na_ordem_da_galeria()
    {
        using var vm = await AbrirAsync("a.jpg");
        var ampliada = vm.Ampliada!;
        Assert.False(ampliada.AnteriorCommand.CanExecute(null));

        ampliada.ProximaCommand.Execute(null);
        Assert.Equal("b.jpg", ampliada.Foto.Nome);
        ampliada.ProximaCommand.Execute(null);
        Assert.Equal("c.heic", ampliada.Foto.Nome);
        Assert.False(ampliada.ProximaCommand.CanExecute(null));
    }

    [Fact]
    public async Task Formato_sem_suporte_e_explicado()
    {
        using var vm = await AbrirAsync("c.heic");

        await vm.Ampliada!.Leitura;

        Assert.StartsWith("O Windows não consegue mostrar", vm.Ampliada.Aviso, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Fecha_pelo_comando_e_quando_o_celular_e_retirado()
    {
        using var vm = await AbrirAsync("a.jpg");
        vm.Ampliada!.FecharCommand.Execute(null);
        Assert.Null(vm.Ampliada);

        vm.AmpliarCommand.Execute(Fotos(vm)[0]);
        Assert.NotNull(vm.Ampliada);
        _servico.Ligados.Clear();
        await vm.VerificarCelularesAsync();
        Assert.Null(vm.Ampliada);
    }

    private static List<FotoViewModel> Fotos(PrincipalViewModel vm) =>
        [.. vm.Linhas.OfType<LinhaDia>().SelectMany(d => d.Fotos)];

    private async Task<PrincipalViewModel> AbrirAsync(string nome)
    {
        var vm = new PrincipalViewModel(_servico, new SeletorFalso(), new PreferenciasEmMemoria(Pasta));
        await vm.VerificarCelularesAsync();
        vm.AmpliarCommand.Execute(Fotos(vm).First(f => f.Nome == nome));
        return vm;
    }
}
