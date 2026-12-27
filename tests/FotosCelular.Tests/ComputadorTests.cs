using FotosCelular.App.Servicos;
using FotosCelular.App.ViewModels;
using FotosCelular.Core;

namespace FotosCelular.Tests;

public sealed class ComputadorTests : ComPastaTemporaria
{
    private readonly ServicoFalso _servico = new();
    private readonly SeletorFalso _seletor = new();
    private readonly string _origem;
    private readonly string _destino;
    private readonly PreferenciasEmMemoria _preferencias;

    public ComputadorTests()
    {
        _origem = Directory.CreateDirectory(Path.Combine(Pasta, "origem")).FullName;
        _destino = Path.Combine(Pasta, "destino");
        _preferencias = new PreferenciasEmMemoria(_destino);
        Directory.CreateDirectory(Path.Combine(_origem, "viagem"));
        File.WriteAllBytes(Path.Combine(_origem, "20261224_210900.jpg"), [1, 2]);
        File.WriteAllBytes(Path.Combine(_origem, "viagem", "praia.png"), [3]);
        File.SetLastWriteTime(Path.Combine(_origem, "viagem", "praia.png"), new DateTime(2026, 12, 20, 10, 0, 0));
        File.WriteAllText(Path.Combine(_origem, "notas.txt"), "não é imagem");
    }

    [Fact]
    public async Task Lista_as_imagens_da_pasta_e_das_subpastas_por_dia()
    {
        using var vm = await EscolherComputadorAsync();

        Assert.Equal(
            [["20261224_210900.jpg"], ["praia.png"]],
            vm.Linhas.OfType<LinhaDia>().Select(d => d.Fotos.Select(f => f.Nome)));
        Assert.Equal("2 fotos na pasta, 2 novas", vm.Titulo);
        Assert.Equal(_origem, _preferencias.PastaOrigem);
    }

    [Fact]
    public async Task Copia_para_o_destino_e_preserva_os_originais()
    {
        using var vm = await EscolherComputadorAsync();
        vm.SelecionarNovasCommand.Execute(null);
        Assert.Equal("Copiar 2 fotos", vm.TextoBotao);

        await vm.DescarregarCommand.ExecuteAsync(null);

        Assert.Equal([1, 2], File.ReadAllBytes(Path.Combine(_destino, "20261224_210900.jpg")));
        Assert.Equal([3], File.ReadAllBytes(Path.Combine(_destino, "praia.png")));
        Assert.Equal(3, Directory.GetFiles(_origem, "*", SearchOption.AllDirectories).Length);
        Assert.Equal("2 fotos na pasta, 0 novas", vm.Titulo);
    }

    [Fact]
    public async Task Desistir_da_escolha_mostra_como_continuar()
    {
        using var vm = new PrincipalViewModel(_servico, _seletor, _preferencias);

        await vm.EscolherTipoCommand.ExecuteAsync(TipoOrigem.Computador);

        Assert.Equal("Escolha uma pasta do computador", vm.AvisoTitulo);
        Assert.True(vm.NoComputador);
    }

    [Fact]
    public async Task Ligar_um_celular_nao_tira_a_pessoa_da_pasta_aberta()
    {
        using var vm = await EscolherComputadorAsync();
        _servico.Ligados.Add(new CelularFalso(new OrigemInfo("a", "Galaxy", TipoOrigem.Android)));

        await vm.VerificarCelularesAsync();

        Assert.Equal(TipoOrigem.Computador, vm.Tipo);
        Assert.Equal("2 fotos na pasta, 2 novas", vm.Titulo);
    }

    [Fact]
    public async Task Volta_do_computador_para_o_celular()
    {
        var celular = new CelularFalso(new OrigemInfo("a", "Galaxy", TipoOrigem.Android));
        celular.Adicionar("a.jpg", [1]);
        _servico.Ligados.Add(celular);
        using var vm = await EscolherComputadorAsync();
        await vm.VerificarCelularesAsync();

        await vm.EscolherTipoCommand.ExecuteAsync(TipoOrigem.Android);

        Assert.Equal("1 foto no Android, 1 nova", vm.Titulo);
    }

    private async Task<PrincipalViewModel> EscolherComputadorAsync()
    {
        _seletor.Resposta = _origem;
        var vm = new PrincipalViewModel(_servico, _seletor, _preferencias);
        await vm.EscolherTipoCommand.ExecuteAsync(TipoOrigem.Computador);
        return vm;
    }
}
