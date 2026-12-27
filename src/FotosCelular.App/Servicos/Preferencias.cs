using System.Text.Json;

namespace FotosCelular.App.Servicos;

public interface IPreferencias
{
    /// <summary>Onde salvar as fotos.</summary>
    string Pasta { get; set; }

    /// <summary>Última pasta do computador em que se buscaram fotos; nulo se nenhuma.</summary>
    string? PastaOrigem { get; set; }

    /// <summary>Mostrar só os nomes dos arquivos, sem miniaturas.</summary>
    bool EmLista { get; set; }

    bool MaisAntigasPrimeiro { get; set; }
}

/// <summary>Guarda as últimas escolhas da pessoa em %APPDATA%\FotosCelular\preferencias.json.</summary>
public sealed class PreferenciasEmArquivo : IPreferencias
{
    private readonly string _arquivo;
    private string _pasta;
    private string? _pastaOrigem;
    private bool _emLista;
    private bool _maisAntigasPrimeiro;

    public PreferenciasEmArquivo(string arquivo)
    {
        _arquivo = arquivo;
        var dados = Ler();
        _pastaOrigem = dados?.PastaOrigem;
        _emLista = dados?.EmLista ?? false;
        _maisAntigasPrimeiro = dados?.MaisAntigasPrimeiro ?? false;
        _pasta = dados?.Pasta ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Celular");
    }

    public static string ArquivoPadrao => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FotosCelular", "preferencias.json");

    public string Pasta
    {
        get => _pasta;
        set
        {
            _pasta = value;
            Gravar();
        }
    }

    public string? PastaOrigem
    {
        get => _pastaOrigem;
        set
        {
            _pastaOrigem = value;
            Gravar();
        }
    }

    public bool EmLista
    {
        get => _emLista;
        set
        {
            _emLista = value;
            Gravar();
        }
    }

    public bool MaisAntigasPrimeiro
    {
        get => _maisAntigasPrimeiro;
        set
        {
            _maisAntigasPrimeiro = value;
            Gravar();
        }
    }

    private Dados? Ler()
    {
        try
        {
            return File.Exists(_arquivo)
                ? JsonSerializer.Deserialize<Dados>(File.ReadAllText(_arquivo))
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private void Gravar()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_arquivo)!);
            File.WriteAllText(_arquivo, JsonSerializer.Serialize(
                new Dados(_pasta, _pastaOrigem, _emLista, _maisAntigasPrimeiro)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Sem gravar, a pasta só não será lembrada na próxima vez.
        }
    }

    private sealed record Dados(
        string? Pasta, string? PastaOrigem = null, bool EmLista = false, bool MaisAntigasPrimeiro = false);
}

/// <summary>Usada na demonstração: nada fica guardado.</summary>
public sealed class PreferenciasEmMemoria(string pasta) : IPreferencias
{
    public string Pasta { get; set; } = pasta;

    public string? PastaOrigem { get; set; }

    public bool EmLista { get; set; }

    public bool MaisAntigasPrimeiro { get; set; }
}
