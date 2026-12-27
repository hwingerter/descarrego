using FotosCelular.App.Servicos;
using FotosCelular.App.ViewModels;
using FotosCelular.Core;

namespace FotosCelular.Tests;

public sealed class VideoTests : ComPastaTemporaria
{
    private static readonly DateTime Dia = new(2026, 12, 24, 10, 0, 0);

    private readonly ServicoFalso _servico = new();
    private readonly CelularFalso _celular = new(new OrigemInfo("a", "Galaxy", TipoOrigem.Android));

    public VideoTests()
    {
        _celular.Adicionar("foto.jpg", [1, 2], Dia);
        _celular.Adicionar("curto.mp4", [1, 2, 3], Dia.AddDays(-1));
        _celular.Adicionar("longo.MOV", new byte[5_000_000], Dia);
        _servico.Ligados.Add(_celular);
    }

    [Theory]
    [InlineData("20261224_210900.mp4", true)]
    [InlineData("IMG_0001.MOV", true)]
    [InlineData(".trashed-1-video.mp4", false)]
    [InlineData("foto.jpg", false)]
    [InlineData("programa.exe", false)]
    public void Reconhece_videos(string nome, bool esperado) => Assert.Equal(esperado, ArquivosDeImagem.EhVideo(nome));

    [Fact]
    public async Task Comeca_em_imagem_e_mostra_so_videos_quando_pedido()
    {
        using var vm = await AbrirAsync();
        Assert.Equal(["foto.jpg"], Nomes(vm));
        Assert.Equal("1 foto no Android, 1 nova", vm.Titulo);

        await vm.EscolherMidiaCommand.ExecuteAsync(TipoMidia.Video);
        Assert.Equal(["longo.MOV", "curto.mp4"], Nomes(vm));
        Assert.Equal("2 vídeos no Android, 2 novos", vm.Titulo);
        Assert.Equal("Nenhum vídeo selecionado", vm.Resumo);
        Assert.Equal(("Detalhes do vídeo", "Só vídeos novos", "Selecionar novos"),
            (vm.TituloDetalhes, vm.TextoSoNovas, vm.TextoSelecionarNovas));
        Assert.Equal(["2 vídeos", "1 vídeo", "1 vídeo"], vm.Datas.Select(d => d.Contagem));
        Assert.Equal("Novo", vm.Detalhada?.Situacao);

        await vm.EscolherMidiaCommand.ExecuteAsync(TipoMidia.Imagem);
        Assert.Equal(["foto.jpg"], Nomes(vm));
        Assert.Equal("Detalhes da foto", vm.TituloDetalhes);
    }

    [Fact]
    public async Task Copia_videos_e_reconhece_os_que_ja_estao_no_destino()
    {
        using var vm = await AbrirAsync();
        await vm.EscolherMidiaCommand.ExecuteAsync(TipoMidia.Video);
        vm.SelecionarNovasCommand.Execute(null);
        Assert.Equal("Descarregar 2 vídeos", vm.TextoBotao);

        await vm.DescarregarCommand.ExecuteAsync(null);

        Assert.Equal(["curto.mp4", "longo.MOV"], Arquivos().Order(StringComparer.Ordinal));
        Assert.StartsWith("2 vídeos copiados para ", vm.Nota, StringComparison.Ordinal);
        Assert.Equal("2 vídeos no Android, 0 novos", vm.Titulo);
        Assert.Equal(100, vm.Percentual);

        vm.SoNovas = true;
        Assert.Equal("Nenhum vídeo novo", vm.AvisoTitulo);
    }

    [Fact]
    public async Task Andamento_avanca_dentro_do_arquivo()
    {
        var fotos = (await _celular.ListarAsync(TipoMidia.Video, null, CancellationToken.None))
            .OrderBy(f => f.Tamanho).ToList();
        var valores = new Anotador();
        _celular.EmPedacos = true;

        await Descarregador.DescarregarAsync(_celular, fotos, Pasta, null, valores, CancellationToken.None);

        Assert.Equal(5_000_003, valores.Lista[^1]);
        Assert.Contains(valores.Lista, v => v is > 1_000_000 and < 5_000_000);
        Assert.Equal(valores.Lista.Order(), valores.Lista);
    }

    [Fact]
    public async Task Video_do_celular_abre_de_copia_temporaria_que_e_apagada()
    {
        using var vm = await AbrirAsync();
        await vm.EscolherMidiaCommand.ExecuteAsync(TipoMidia.Video);
        vm.AmpliarCommand.Execute(vm.Detalhada);
        var ampliada = vm.Ampliada!;
        await ampliada.Leitura;

        var caminho = ampliada.Video!.LocalPath;
        Assert.Equal(5_000_000, new FileInfo(caminho).Length);
        Assert.Equal(".MOV", Path.GetExtension(caminho));
        Assert.True(ampliada.AbrirNoWindowsCommand.CanExecute(null));

        ampliada.FecharCommand.Execute(null);
        await ampliada.Limpeza;
        Assert.Null(ampliada.Video);
        Assert.False(File.Exists(caminho));
        Assert.Empty(Arquivos());
    }

    [Fact]
    public async Task Video_do_computador_toca_do_proprio_arquivo_e_nao_e_apagado()
    {
        var caminho = Path.Combine(Pasta, "festa.mp4");
        await File.WriteAllBytesAsync(caminho, [1, 2, 3]);
        await File.WriteAllBytesAsync(Path.Combine(Pasta, "foto.jpg"), [1]);
        var preferencias = new PreferenciasEmMemoria(Path.Combine(Pasta, "destino")) { PastaOrigem = Pasta };
        using var vm = new PrincipalViewModel(_servico, new SeletorFalso(), preferencias);
        await vm.EscolherTipoCommand.ExecuteAsync(TipoOrigem.Computador);
        await vm.EscolherMidiaCommand.ExecuteAsync(TipoMidia.Video);
        Assert.Equal(["festa.mp4"], Nomes(vm));

        vm.AmpliarCommand.Execute(vm.Detalhada);
        var ampliada = vm.Ampliada!;
        await ampliada.Leitura;
        Assert.Equal(caminho, ampliada.Video!.LocalPath);

        ampliada.FecharCommand.Execute(null);
        await ampliada.Limpeza;
        Assert.True(File.Exists(caminho));
    }

    private static List<string> Nomes(PrincipalViewModel vm) =>
        [.. vm.Linhas.OfType<LinhaDia>().SelectMany(d => d.Fotos).Select(f => f.Nome)];

    private async Task<PrincipalViewModel> AbrirAsync()
    {
        var vm = new PrincipalViewModel(_servico, new SeletorFalso(), new PreferenciasEmMemoria(Pasta));
        await vm.VerificarCelularesAsync();
        return vm;
    }

    private sealed class Anotador : IProgress<long>
    {
        public List<long> Lista { get; } = [];

        public void Report(long value) => Lista.Add(value);
    }
}
