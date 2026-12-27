using FotosCelular.App.ViewModels;
using FotosCelular.Core;
using FotosCelular.Dispositivos;

namespace FotosCelular.Tests;

public class RegrasTests
{
    [Theory]
    [InlineData("a.jpg", true)]
    [InlineData("IMG_1.HEIC", true)]
    [InlineData("video.mp4", false)]
    [InlineData("IMG_1.AAE", false)]
    [InlineData(".trashed-123-a.jpg", false)]
    public void Reconhece_imagens(string nome, bool esperado) =>
        Assert.Equal(esperado, ArquivosDeImagem.EhImagem(nome));

    [Theory]
    [InlineData("20261224_210900.jpg")]
    [InlineData("IMG_20261224_210900.jpg")]
    [InlineData("Screenshot_20261224-210900_App.png")]
    public void Le_a_data_pelo_nome(string nome) =>
        Assert.Equal(new DateTime(2026, 12, 24, 21, 9, 0), ArquivosDeImagem.DataPeloNome(nome));

    [Theory]
    [InlineData("IMG_2087.HEIC")]
    [InlineData("20269924_210900.jpg")]
    [InlineData("PXL_20261224_210900123.jpg")]
    public void Nao_inventa_data(string nome) => Assert.Null(ArquivosDeImagem.DataPeloNome(nome));

    [Theory]
    [InlineData(@"\\?\usb#vid_05ac&pid_12a8&mi_00#6&1&0&0000#{6ac27878-a6fa-4155-ba85-f98f491d4f33}", TipoOrigem.IPhone)]
    [InlineData(@"\\?\usb#vid_04e8&pid_6860&ms_comp_mtp#6&1&0&0000#{6ac27878-a6fa-4155-ba85-f98f491d4f33}", TipoOrigem.Android)]
    [InlineData(@"\\?\swd#wpdbusenum#_??_usbstor#disk&ven_kingston#{6ac27878-a6fa-4155-ba85-f98f491d4f33}", null)]
    public void Identifica_o_aparelho(string id, TipoOrigem? esperado) =>
        Assert.Equal(esperado, IdentificadorUsb.Tipo(id));

    [Fact]
    public void Escreve_o_dia_em_portugues()
    {
        Assert.Equal("Quinta-feira, 24 de dezembro", LinhaDia.Formatar(new DateTime(2026, 12, 24), 2026));
        Assert.Equal("Quarta-feira, 24 de dezembro de 2025", LinhaDia.Formatar(new DateTime(2025, 12, 24), 2026));
        Assert.Equal("Sem data", LinhaDia.Formatar(null, 2026));
    }
}
