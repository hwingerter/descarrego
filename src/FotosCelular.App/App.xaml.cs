using System.Windows;
using System.Windows.Threading;
using FotosCelular.App.Demonstracao;
using FotosCelular.App.Servicos;
using FotosCelular.App.ViewModels;
using FotosCelular.Dispositivos;

namespace FotosCelular.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += AoFalhar;
        VideoTemporario.ApagarSobras();

        var viewModel = e.Args.Contains("--demo")
            ? new PrincipalViewModel(
                new ServicoCelularesDemo(),
                new SeletorPastaWindows(),
                new PreferenciasEmMemoria(Path.Combine(Path.GetTempPath(), "FotosCelular-demonstracao")))
            : new PrincipalViewModel(
                new ServicoCelularesUsb(),
                new SeletorPastaWindows(),
                new PreferenciasEmArquivo(PreferenciasEmArquivo.ArquivoPadrao));

        new JanelaPrincipal(viewModel).Show();
    }

    /// <summary>Erro não previsto: registra e avisa, em vez de o programa sumir da tela.</summary>
    private void AoFalhar(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        DispatcherUnhandledException -= AoFalhar;
        var registro = RegistroDeErros.Gravar(e.Exception);
        MessageBox.Show(
            "O programa encontrou um erro e precisa fechar. Os arquivos do celular não foram alterados."
                + (registro is null ? "" : $"\n\nDetalhes em:\n{registro}"),
            "Descarrego",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        Shutdown(1);
    }
}
