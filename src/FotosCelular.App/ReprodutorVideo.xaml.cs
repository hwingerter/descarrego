using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace FotosCelular.App;

/// <summary>Toca um vídeo do computador, com pausa, posição e som.</summary>
public partial class ReprodutorVideo : UserControl
{
    public static readonly DependencyProperty VideoProperty = DependencyProperty.Register(
        nameof(Video), typeof(Uri), typeof(ReprodutorVideo),
        new PropertyMetadata(null, (d, _) => ((ReprodutorVideo)d).Trocar()));

    public static readonly DependencyProperty OrientacaoProperty = DependencyProperty.Register(
        nameof(Orientacao), typeof(int), typeof(ReprodutorVideo), new PropertyMetadata(0));

    private readonly DispatcherTimer _relogio = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private bool _acompanhando;

    public ReprodutorVideo()
    {
        InitializeComponent();
        _relogio.Tick += (_, _) => AcompanharPosicao();
        Unloaded += (_, _) => Parar();
    }

    /// <summary>O vídeo não pôde ser tocado.</summary>
    public event EventHandler? Falhou;

    public Uri? Video
    {
        get => (Uri?)GetValue(VideoProperty);
        set => SetValue(VideoProperty, value);
    }

    /// <summary>Graus a girar, conforme o celular anotou ao gravar.</summary>
    public int Orientacao
    {
        get => (int)GetValue(OrientacaoProperty);
        set => SetValue(OrientacaoProperty, value);
    }

    public bool Tocando { get; private set; }

    public void TocarOuPausar()
    {
        if (!Controles.IsEnabled)
        {
            return;
        }

        if (Tocando)
        {
            Midia.Pause();
        }
        else
        {
            if (Posicao.Value >= Posicao.Maximum)
            {
                Midia.Position = TimeSpan.Zero;
            }

            Midia.Play();
        }

        Marcar(!Tocando);
    }

    private void Trocar()
    {
        Parar();
        if (Video is not null)
        {
            Midia.LayoutTransform = Orientacao == 0 ? Transform.Identity : new RotateTransform(Orientacao);
            Midia.Source = Video;
            Midia.Play();
            Marcar(true);
        }
    }

    private void Parar()
    {
        _relogio.Stop();
        Midia.Close();
        Midia.Source = null; // Solta o arquivo.
        Controles.IsEnabled = false;
        Marcar(false);
    }

    private void Marcar(bool tocando)
    {
        Tocando = tocando;
        var acao = tocando ? "Pausar" : "Tocar";
        BotaoTocar.Tag = FindResource(tocando ? "IconePausar" : "IconeTocar");
        BotaoTocar.ToolTip = acao + " (espaço)";
        AutomationProperties.SetName(BotaoTocar, acao);
    }

    private void AcompanharPosicao()
    {
        // Enquanto a pessoa arrasta, quem manda é ela.
        if (Posicao.IsMouseCaptureWithin)
        {
            return;
        }

        _acompanhando = true;
        Posicao.Value = Midia.Position.TotalSeconds;
        _acompanhando = false;
        MostrarTempo();
    }

    private void MostrarTempo() =>
        Tempo.Text = $"{Formatar(Midia.Position)} / {Formatar(TimeSpan.FromSeconds(Posicao.Maximum))}";

    private static string Formatar(TimeSpan t) => t.ToString(t.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss", CultureInfo.InvariantCulture);

    private void AoAbrir(object sender, RoutedEventArgs e)
    {
        if (!Midia.HasVideo)
        {
            // Sem o codec, o Windows toca só o som e deixa a tela preta.
            Parar();
            Falhou?.Invoke(this, EventArgs.Empty);
            return;
        }

        Posicao.Maximum = Midia.NaturalDuration.HasTimeSpan ? Midia.NaturalDuration.TimeSpan.TotalSeconds : 0;
        Controles.IsEnabled = true;
        AcompanharPosicao();
        _relogio.Start();
    }

    private void AoTerminar(object sender, RoutedEventArgs e)
    {
        Midia.Pause();
        AcompanharPosicao();
        Marcar(false);
    }

    private void AoFalhar(object? sender, ExceptionRoutedEventArgs e)
    {
        Parar();
        Falhou?.Invoke(this, EventArgs.Empty);
    }

    private void AoMoverPosicao(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_acompanhando && Controles.IsEnabled)
        {
            Midia.Position = TimeSpan.FromSeconds(e.NewValue);
            MostrarTempo();
        }
    }

    private void AoTocarOuPausar(object sender, RoutedEventArgs e) => TocarOuPausar();

    private void AoClicarNoVideo(object sender, MouseButtonEventArgs e) => TocarOuPausar();

    private void AoMudarSom(object sender, RoutedEventArgs e)
    {
        Midia.IsMuted = !Midia.IsMuted;
        BotaoSom.Content = Midia.IsMuted ? "Ligar o som" : "Tirar o som";
    }
}
