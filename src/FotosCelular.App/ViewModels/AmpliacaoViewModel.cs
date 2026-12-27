using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FotosCelular.App.Servicos;
using FotosCelular.Core;

namespace FotosCelular.App.ViewModels;

/// <summary>Uma foto vista em tamanho grande, com passagem para a anterior e a próxima da galeria.</summary>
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

    /// <summary>A leitura da foto atual, para quem precisar esperar por ela.</summary>
    public Task Leitura { get; private set; }

    public void Dispose()
    {
        _leitura?.Cancel();
        _leitura = null;
    }

    [RelayCommand]
    private void Fechar() => _fechar();

    [RelayCommand]
    private void AlternarSelecao() => Foto.Selecionada = !Foto.Selecionada;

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
        var leitura = _leitura = new CancellationTokenSource();
        var ct = leitura.Token;
        var foto = Foto.Foto;

        // A miniatura ocupa o lugar enquanto a foto inteira chega do celular.
        Imagem = Foto.Miniatura;
        Aviso = "Abrindo a foto…";
        try
        {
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
        catch (OperationCanceledException)
        {
            // A pessoa passou para outra foto ou fechou.
        }
        catch (Exception ex)
        {
            if (!ct.IsCancellationRequested)
            {
                Aviso = $"Não foi possível abrir a foto. ({ex.Message})";
            }
        }
    }
}
