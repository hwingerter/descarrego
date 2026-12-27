using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FotosCelular.App.Servicos;
using FotosCelular.Core;

namespace FotosCelular.App.ViewModels;

/// <summary>Uma foto ou um vídeo em tamanho grande, com passagem para o anterior e o próximo da galeria.</summary>
public sealed partial class AmpliacaoViewModel : ObservableObject, IDisposable
{
    // Suficiente para uma tela grande, sem gastar centenas de megabytes com a foto inteira.
    private const int LarguraMaxima = 2560;

    private readonly IOrigemFotos _origem;
    private readonly IReadOnlyList<FotoViewModel> _fotos;
    private readonly Action _fechar;
    private CancellationTokenSource? _leitura;
    private int _indice;

    [ObservableProperty]
    private BitmapSource? _imagem;

    /// <summary>O vídeo pronto para tocar; nulo em fotos e enquanto ele chega do celular.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AbrirNoWindowsCommand))]
    private Uri? _video;

    [ObservableProperty]
    private int _orientacao;

    [ObservableProperty]
    private string _aviso = "";

    public AmpliacaoViewModel(
        IOrigemFotos origem, IReadOnlyList<FotoViewModel> fotos, FotoViewModel inicial, Action fechar)
    {
        _origem = origem;
        _fotos = fotos;
        _fechar = fechar;
        _indice = Math.Max(0, fotos.ToList().IndexOf(inicial));
        Leitura = MostrarAsync();
    }

    public FotoViewModel Foto => _fotos[_indice];

    public string Posicao => $"{_indice + 1} de {_fotos.Count}";

    /// <summary>A leitura atual, para quem precisar esperar por ela.</summary>
    public Task Leitura { get; private set; }

    /// <summary>A última cópia temporária sendo apagada, para quem precisar esperar por isso.</summary>
    public Task Limpeza { get; private set; } = Task.CompletedTask;

    private string? Temporario { get; set; }

    public void Dispose()
    {
        _leitura?.Cancel();
        _leitura = null;
        SoltarVideo();
    }

    /// <summary>Chamado pela tela quando o reprodutor não consegue tocar o vídeo.</summary>
    public void InformarFalhaNoVideo() => Aviso =
        "O programa não consegue tocar este formato. Use “Abrir no Windows” ou copie o vídeo normalmente.";

    [RelayCommand]
    private void Fechar() => _fechar();

    [RelayCommand]
    private void AlternarSelecao() => Foto.Selecionada = !Foto.Selecionada;

    private bool TemVideo() => Video is not null;

    [RelayCommand(CanExecute = nameof(TemVideo))]
    private void AbrirNoWindows()
    {
        try
        {
            // O caminho só pode ter extensão de vídeo: a lista não aceita outro tipo de arquivo.
            Process.Start(new ProcessStartInfo(Video!.LocalPath) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception ex) when (ex is Win32Exception or IOException)
        {
            Aviso = $"O Windows não conseguiu abrir o vídeo. ({ex.Message})";
        }
    }

    private bool TemAnterior() => _indice > 0;

    private bool TemProxima() => _indice < _fotos.Count - 1;

    [RelayCommand(CanExecute = nameof(TemAnterior))]
    private void Anterior() => Ir(-1);

    [RelayCommand(CanExecute = nameof(TemProxima))]
    private void Proxima() => Ir(1);

    private void Ir(int passo)
    {
        _indice += passo;
        OnPropertyChanged(nameof(Foto));
        OnPropertyChanged(nameof(Posicao));
        AnteriorCommand.NotifyCanExecuteChanged();
        ProximaCommand.NotifyCanExecuteChanged();
        Leitura = MostrarAsync();
    }

    private async Task MostrarAsync()
    {
        _leitura?.Cancel();
        SoltarVideo();
        var leitura = _leitura = new CancellationTokenSource();
        var ct = leitura.Token;
        var foto = Foto;

        // A miniatura ocupa o lugar enquanto o arquivo inteiro chega do celular.
        Imagem = foto.Miniatura;
        try
        {
            if (foto.EhVideo)
            {
                await MostrarVideoAsync(foto.Foto, ct);
            }
            else
            {
                await MostrarImagemAsync(foto.Foto, ct);
            }
        }
        catch (OperationCanceledException)
        {
            // A pessoa passou para outro item ou fechou.
        }
        catch (Exception ex)
        {
            if (!ct.IsCancellationRequested)
            {
                Aviso = $"Não foi possível abrir {(foto.EhVideo ? "o vídeo" : "a foto")}. ({ex.Message})";
            }
        }
    }

    private async Task MostrarImagemAsync(Foto foto, CancellationToken ct)
    {
        Aviso = "Abrindo a foto…";
        var imagem = await Task.Run(
            async () =>
            {
                using var memoria = new MemoryStream();
                await _origem.CopiarAsync(foto, memoria, ct).ConfigureAwait(false);
                return CarregadorMiniaturas.Decodificar(memoria.ToArray(), LarguraMaxima);
            },
            ct);
        ct.ThrowIfCancellationRequested();
        Imagem = imagem ?? Imagem;
        Aviso = imagem is null
            ? "O Windows não consegue mostrar este formato em tamanho grande. A foto pode ser copiada normalmente."
            : "";
    }

    private async Task MostrarVideoAsync(Foto foto, CancellationToken ct)
    {
        Aviso = "Abrindo o vídeo…";
        var caminho = _origem.CaminhoLocal(foto);
        if (caminho is null)
        {
            var temporario = caminho = VideoTemporario.Reservar(foto.Nome, foto.Tamanho);
            var andamento = new Progress<long>(b =>
            {
                if (!ct.IsCancellationRequested && Video is null)
                {
                    Aviso = $"Trazendo o vídeo do celular… {Math.Min(100, 100 * b / Math.Max(1, foto.Tamanho))}%";
                }
            });
            try
            {
                await Task.Run(() => TrazerAsync(foto, temporario, andamento, ct), ct);
                ct.ThrowIfCancellationRequested();
            }
            catch
            {
                Limpeza = VideoTemporario.ApagarAsync(temporario);
                throw;
            }

            Temporario = temporario;
        }

        var graus = await Task.Run(() => MiniaturaDoWindows.Orientacao(caminho), ct);
        ct.ThrowIfCancellationRequested();
        Orientacao = graus;
        Aviso = "";
        Video = new Uri(caminho);
    }

    private async Task TrazerAsync(Foto foto, string caminho, IProgress<long> andamento, CancellationToken ct)
    {
        var arquivo = new FileStream(caminho, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16, useAsync: true);
        await using (arquivo.ConfigureAwait(false))
        {
            await _origem.CopiarAsync(foto, new AndamentoStream(arquivo, andamento.Report), ct).ConfigureAwait(false);
        }
    }

    private void SoltarVideo()
    {
        // Primeiro a tela para o vídeo; só depois o arquivo pode ser apagado.
        Video = null;
        if (Temporario is { } caminho)
        {
            Temporario = null;
            Limpeza = VideoTemporario.ApagarAsync(caminho);
        }
    }
}
