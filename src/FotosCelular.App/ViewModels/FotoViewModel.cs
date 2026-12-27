using System.Globalization;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using FotosCelular.App.Servicos;
using FotosCelular.Core;

namespace FotosCelular.App.ViewModels;

public sealed partial class FotoViewModel(
    Foto foto, string etiquetaCopiada, CarregadorMiniaturas miniaturas, Action<FotoViewModel> aoMudarSelecao)
    : ObservableObject
{
    private static readonly CultureInfo Portugues = CultureInfo.GetCultureInfo("pt-BR");

    private BitmapSource? _miniatura;
    private bool _miniaturaPedida;

    [ObservableProperty]
    private bool _selecionada;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Descricao), nameof(Situacao))]
    private bool _noComputador;

    /// <summary>É a foto mostrada no painel de detalhes.</summary>
    [ObservableProperty]
    private bool _emDetalhe;

    public Foto Foto { get; } = foto;

    public string Nome => Foto.Nome;

    /// <summary>Texto mostrado sobre a foto que já está na pasta de destino.</summary>
    public string EtiquetaCopiada { get; } = etiquetaCopiada;

    public bool EhVideo { get; } = ArquivosDeImagem.EhVideo(foto.Nome);

    public string TextoAbrir => EhVideo ? "Assistir ao vídeo" : "Ampliar a foto";

    public string DataTexto => Foto.Data?.ToString("dd/MM/yyyy", Portugues) ?? "Sem data";

    public string HoraTexto => Foto.Data?.ToString("HH:mm", Portugues) ?? "Sem hora";

    public string TamanhoTexto => Foto.Tamanho < 1_000_000
        ? Math.Ceiling(Foto.Tamanho / 1000.0).ToString("N0", Portugues) + " KB"
        : (Foto.Tamanho / 1_000_000.0).ToString("N1", Portugues) + " MB";

    public string Situacao => NoComputador ? EtiquetaCopiada : EhVideo ? "Novo" : "Nova";

    public string Descricao
    {
        get
        {
            var data = Foto.Data is { } d ? ", " + d.ToString("d 'de' MMMM, HH:mm", Portugues) : "";
            return Nome + data + (NoComputador ? ", " + EtiquetaCopiada.ToLower(Portugues) : "");
        }
    }

    /// <summary>
    /// Só é lida quando a foto aparece na tela (a lista é virtualizada), e é aí que a imagem é pedida à origem.
    /// </summary>
    public BitmapSource? Miniatura
    {
        get
        {
            if (_miniatura is null && !_miniaturaPedida)
            {
                _miniaturaPedida = true;
                miniaturas.Pedir(this);
            }

            return _miniatura;
        }
    }

    public void ReceberMiniatura(BitmapSource miniatura)
    {
        _miniatura = miniatura;
        OnPropertyChanged(nameof(Miniatura));
    }

    /// <summary>Libera a memória; a imagem volta a ser pedida se a foto reaparecer na tela.</summary>
    public void DescartarMiniatura()
    {
        _miniatura = null;
        _miniaturaPedida = false;
    }

    partial void OnSelecionadaChanged(bool value) => aoMudarSelecao(this);
}
