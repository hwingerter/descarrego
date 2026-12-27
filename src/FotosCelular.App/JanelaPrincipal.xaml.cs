using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Input;
using FotosCelular.App.ViewModels;
using FotosCelular.Core;

namespace FotosCelular.App;

public partial class JanelaPrincipal : Window
{
    private const double MargemDaGaleria = 36;

    // Com cabeçalho próprio, a janela maximizada passa da tela por esta medida de cada lado.
    private const double SobraMaximizada = 8;

    private readonly PrincipalViewModel _viewModel;
    private IInputElement? _focoAnterior;
    private bool _devolvendoFoco;
    private readonly DispatcherTimer _verificacao = new() { Interval = TimeSpan.FromSeconds(3) };

    private readonly RelayCommand _tocarOuPausar;

    public JanelaPrincipal(PrincipalViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        _tocarOuPausar = new RelayCommand(Reprodutor.TocarOuPausar);

        MarcarAba();
        StateChanged += (_, _) => AjustarAoEstado();
        viewModel.PropertyChanged += AoMudarPropriedade;
        _verificacao.Tick += async (_, _) => await _viewModel.VerificarCelularesAsync();
        Loaded += async (_, _) =>
        {
            _verificacao.Start();
            await _viewModel.VerificarCelularesAsync();
        };
        Closed += (_, _) =>
        {
            _verificacao.Stop();
            _viewModel.Dispose();
        };
    }

    private void AoMudarPropriedade(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PrincipalViewModel.Tipo))
        {
            MarcarAba();
        }
        else if (e.PropertyName == nameof(PrincipalViewModel.Ampliada))
        {
            MoverFoco();
        }
        else if (e.PropertyName is nameof(PrincipalViewModel.EmLista)
            or nameof(PrincipalViewModel.MaisAntigasPrimeiro)
            or nameof(PrincipalViewModel.SoNovas)
            or nameof(PrincipalViewModel.Filtro)
            or nameof(PrincipalViewModel.DataInicial)
            or nameof(PrincipalViewModel.DataFinal))
        {
            // Outra ordem ou outro filtro: a posição antiga da rolagem não quer dizer mais nada.
            (Galeria.Template.FindName("Rolagem", Galeria) as ScrollViewer)?.ScrollToTop();
        }
    }

    private void MoverFoco()
    {
        if (_viewModel.Ampliada is not null)
        {
            _focoAnterior = Keyboard.FocusedElement;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () => Ampliacao.Focus());
        }
        else
        {
            // Volta à foto de onde a ampliação partiu, sem trocar os detalhes da última que foi vista.
            _devolvendoFoco = true;
            Keyboard.Focus(_focoAnterior);
            _devolvendoFoco = false;
            _focoAnterior = null;
        }
    }

    private void AoPressionarFoto(object sender, MouseButtonEventArgs e)
    {
        if (Foto(sender) is not { } foto)
        {
            return;
        }

        _viewModel.Detalhada = foto;
        if (e.ClickCount == 2)
        {
            e.Handled = true;
            _viewModel.AmpliarCommand.Execute(foto);
        }
    }

    /// <summary>Quem percorre a galeria pelo teclado também vê os detalhes de cada foto.</summary>
    private void AoFocarFoto(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!_devolvendoFoco && Foto(sender) is { } foto)
        {
            _viewModel.Detalhada = foto;
        }
    }

    private void AoTeclarNaFoto(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Foto(sender) is { } foto)
        {
            e.Handled = true;
            _viewModel.AmpliarCommand.Execute(foto);
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        var comando = _viewModel.Ampliada is not { } ampliada ? null : e.Key switch
        {
            Key.Escape => ampliada.FecharCommand,
            Key.Left => ampliada.AnteriorCommand,
            Key.Right => ampliada.ProximaCommand,
            // Com um botão em foco, o espaço continua sendo o clique dele.
            Key.Space when Ampliacao.IsFocused && ampliada.Video is not null => _tocarOuPausar,
            _ => null,
        };
        if (comando is not null)
        {
            e.Handled = true;
            if (comando.CanExecute(null))
            {
                comando.Execute(null);
            }
        }
    }

    private void AoClicarSobre(object sender, RoutedEventArgs e) => new JanelaSobre { Owner = this }.ShowDialog();

    private void AoMinimizar(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void AoMaximizar(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            SystemCommands.RestoreWindow(this);
        }
        else
        {
            SystemCommands.MaximizeWindow(this);
        }
    }

    private void AoFechar(object sender, RoutedEventArgs e) => Close();

    private void AjustarAoEstado()
    {
        var maximizada = WindowState == WindowState.Maximized;
        var acao = maximizada ? "Restaurar" : "Maximizar";
        Raiz.Margin = new Thickness(maximizada ? SobraMaximizada : 0);
        BotaoMaximizar.Tag = FindResource(maximizada ? "IconeRestaurar" : "IconeMaximizar");
        BotaoMaximizar.ToolTip = acao;
        AutomationProperties.SetName(BotaoMaximizar, acao);
    }

    private void AoFalharVideo(object? sender, EventArgs e) => _viewModel.Ampliada?.InformarFalhaNoVideo();

    private void AoMudarTamanhoDaBarra(object sender, SizeChangedEventArgs e)
    {
        const double folga = 16;
        // Soma os itens porque a largura do grupo já vem cortada quando falta espaço.
        static double Largura(Panel grupo) => grupo.Children.Cast<UIElement>().Sum(i => i.DesiredSize.Width);
        var cabe = Largura(Opcoes) + Largura(Acoes) + folga <= Barra.ActualWidth;
        DockPanel.SetDock(Acoes, cabe ? Dock.Right : Dock.Bottom);
        Acoes.Margin = new Thickness(0, cabe ? 0 : 8, 0, 0);
    }

    private static FotoViewModel? Foto(object elemento) =>
        (elemento as FrameworkElement)?.DataContext as FotoViewModel;

    private void MarcarAba()
    {
        AbaAndroid.IsChecked = _viewModel.Tipo == TipoOrigem.Android;
        AbaIPhone.IsChecked = _viewModel.Tipo == TipoOrigem.IPhone;
        AbaComputador.IsChecked = _viewModel.Tipo == TipoOrigem.Computador;
    }

    private void AoMudarTamanhoDaGaleria(object sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged)
        {
            _viewModel.DefinirLargura(
                e.NewSize.Width - MargemDaGaleria - SystemParameters.VerticalScrollBarWidth);
        }
    }
}
