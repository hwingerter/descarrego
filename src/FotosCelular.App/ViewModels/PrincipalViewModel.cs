using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FotosCelular.App.Servicos;
using FotosCelular.Core;

namespace FotosCelular.App.ViewModels;

public sealed partial class PrincipalViewModel : ObservableObject, IDisposable
{
    private static readonly CultureInfo Portugues = CultureInfo.GetCultureInfo("pt-BR");

    // A caixa de seleção ocupa este espaço ao lado da imagem (estilo CaixaFoto).
    private const double LarguraCaixa = 26;

    private readonly IServicoCelulares _servico;
    private readonly ISeletorPasta _seletorPasta;
    private readonly IPreferencias _preferencias;
    private readonly CarregadorMiniaturas _miniaturas = new();

    private List<FotoViewModel> _fotos = [];
    private List<LinhaDia> _dias = [];
    private IReadOnlyList<OrigemInfo> _conectados = [];
    private IOrigemFotos? _celular;

    // Definido antes de conectar: um aparelho lento não pode ser aberto de novo a cada verificação.
    private string? _idAberto;
    private CancellationTokenSource? _leitura;
    private CancellationTokenSource? _copia;
    private bool _verificando;
    private bool _tipoEscolhidoPelaPessoa;
    private bool _alterandoVarias;
    private bool _mudandoBusca;
    private double _larguraDisponivel = 1080;
    private int _colunas = 6;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Dica), nameof(NoComputador))]
    private TipoOrigem _tipo = TipoOrigem.Android;

    /// <summary>O que é listado: imagens ou vídeos.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EmVideo), nameof(TituloDetalhes), nameof(TextoSoNovas), nameof(TextoSelecionarNovas))]
    private TipoMidia _midia;

    [ObservableProperty]
    private bool _soNovas;

    /// <summary>Modo lista: só os nomes dos arquivos. Falso para miniaturas.</summary>
    [ObservableProperty]
    private bool _emLista;

    [ObservableProperty]
    private bool _maisAntigasPrimeiro;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PedeFim), nameof(DataEscolhida))]
    private FiltroData _filtro;

    /// <summary>O dia procurado, ou o começo do período. Nulo não limita.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DataEscolhida))]
    private DateTime? _dataInicial;

    [ObservableProperty]
    private DateTime? _dataFinal;

    [ObservableProperty]
    private string _pasta;

    [ObservableProperty]
    private IReadOnlyList<LinhaGaleria> _linhas = [];

    /// <summary>O painel de datas: a quantidade de fotos de cada dia, sem contar os filtros.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DataEscolhida))]
    private IReadOnlyList<DataDaLista> _datas = [];

    /// <summary>A foto do painel de detalhes; está sempre entre as que a galeria mostra.</summary>
    [ObservableProperty]
    private FotoViewModel? _detalhada;

    [ObservableProperty]
    private string _titulo = "";

    [ObservableProperty]
    private string _resumo = "Nenhuma foto selecionada";

    [ObservableProperty]
    private string _nota = "";

    [ObservableProperty]
    private string _textoBotao = "Descarregar";

    [ObservableProperty]
    private double _percentual;

    /// <summary>A foto vista em tamanho grande; nulo quando a galeria está à mostra.</summary>
    [ObservableProperty]
    private AmpliacaoViewModel? _ampliada;

    /// <summary>Texto no lugar da galeria quando não há fotos a mostrar.</summary>
    [ObservableProperty]
    private string _avisoTitulo = "";

    [ObservableProperty]
    private string _avisoTexto = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Livre))]
    [NotifyCanExecuteChangedFor(nameof(DescarregarCommand), nameof(CancelarCommand), nameof(EscolherTipoCommand),
        nameof(SelecionarNovasCommand), nameof(LimparCommand), nameof(AlternarDiaCommand),
        nameof(ProcurarPastaCommand), nameof(AtualizarCommand), nameof(EscolherOrigemCommand),
        nameof(MostrarComoCommand), nameof(BuscarPeriodoCommand),
        nameof(EscolherMidiaCommand))]
    private bool _copiando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AlturaFoto))]
    private double _larguraFoto = 170;

    [ObservableProperty]
    private double _larguraNome = 240;

    public PrincipalViewModel(IServicoCelulares servico, ISeletorPasta seletorPasta, IPreferencias preferencias)
    {
        _servico = servico;
        _seletorPasta = seletorPasta;
        _preferencias = preferencias;
        _pasta = preferencias.Pasta;
        _emLista = preferencias.EmLista;
        _maisAntigasPrimeiro = preferencias.MaisAntigasPrimeiro;
        _nota = NotaPadrao;
        MostrarSemOrigem();
    }

    public bool Livre => !Copiando;

    public bool EmVideo => Midia == TipoMidia.Video;

    public string TituloDetalhes => $"Detalhes d{Palavras.Flexionar("")} {Palavras.Singular}";

    public string TextoSoNovas => $"Só {Palavras.Plural} {Palavras.Flexionar("nov", plural: true)}";

    public string TextoSelecionarNovas => $"Selecionar {Palavras.Flexionar("nov", plural: true)}";

    private Vocabulario Palavras => Vocabulario.De(Midia);

    /// <summary>
    /// A linha marcada no painel de datas; nenhuma durante a busca por período.
    /// A lista da tela devolve nulo quando os itens são trocados, e isso não é uma escolha da pessoa.
    /// </summary>
    public DataDaLista? DataEscolhida
    {
        get => Filtro == FiltroData.Dia
            ? Datas.FirstOrDefault(d => d.Filtro == FiltroData.Dia && d.Dia == DataInicial?.Date)
            : Datas.FirstOrDefault(d => d.Filtro == Filtro);
        set
        {
            if (value is not null && value != DataEscolhida)
            {
                Buscar(value.Filtro, value.Dia, null);
            }
        }
    }

    public bool PedeFim => Filtro == FiltroData.Periodo;

    public double AlturaFoto => Math.Round((LarguraFoto - LarguraCaixa) * 3 / 4);

    /// <summary>As fotos vêm de uma pasta do computador, e não de um celular.</summary>
    public bool NoComputador => Tipo == TipoOrigem.Computador;

    public string Dica => Tipo switch
    {
        TipoOrigem.IPhone => "Mantenha o iPhone desbloqueado e toque em “Confiar”.",
        TipoOrigem.Android => "No Android, escolha “Transferência de arquivos” no aviso do USB.",
        _ => _preferencias.PastaOrigem ?? $"Escolha a pasta em que {Palavras.Os} {Palavras.Plural} estão.",
    };

    private string NotaPadrao => NoComputador
        ? "O programa só copia. Os arquivos originais ficam onde estão."
        : "O programa só copia. Nada é apagado do celular.";

    private string Local => Tipo switch
    {
        TipoOrigem.IPhone => "no iPhone",
        TipoOrigem.Android => "no Android",
        _ => "na pasta",
    };

    private string Verbo => NoComputador ? "Copiar" : "Descarregar";

    private IEnumerable<FotoViewModel> Selecionadas => _fotos.Where(f => f.Selecionada);

    /// <summary>Chamado de tempos em tempos pela janela para perceber cabo ligado ou retirado.</summary>
    public async Task VerificarCelularesAsync()
    {
        if (_verificando || Copiando)
        {
            return;
        }

        _verificando = true;
        try
        {
            _conectados = await _servico.ListarAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            _conectados = [];
            if (!NoComputador)
            {
                MostrarAviso("Não foi possível procurar celulares", ex.Message);
            }

            return;
        }
        finally
        {
            _verificando = false;
        }

        if (Copiando || NoComputador)
        {
            return;
        }

        // Com um só aparelho ligado, abre o tipo certo sem exigir um clique.
        if (!_tipoEscolhidoPelaPessoa && _conectados.Count > 0 && _conectados.All(c => c.Tipo != Tipo))
        {
            Tipo = _conectados[0].Tipo;
        }

        var desejado = _conectados.FirstOrDefault(c => c.Tipo == Tipo);
        if (desejado?.Id != _idAberto)
        {
            await AbrirAsync(desejado);
        }
    }

    /// <summary>Recalcula as fileiras quando a janela muda de largura.</summary>
    public void DefinirLargura(double disponivel)
    {
        _larguraDisponivel = disponivel;
        if (CalcularColunas())
        {
            MontarLinhas();
        }
    }

    /// <summary>Distribui a largura entre as colunas; devolve se a quantidade delas mudou.</summary>
    private bool CalcularColunas()
    {
        const double espaco = 12;
        var minima = EmLista ? 210.0 : 158.0;
        var colunas = Math.Max(1, (int)((_larguraDisponivel + espaco) / (minima + espaco)));
        var largura = Math.Max(minima, Math.Floor((_larguraDisponivel - espaco * (colunas - 1)) / colunas));
        if (EmLista)
        {
            LarguraNome = largura;
        }
        else
        {
            LarguraFoto = largura;
        }

        var mudou = colunas != _colunas;
        _colunas = colunas;
        return mudou;
    }

    public void Dispose()
    {
        _copia?.Cancel();
        FecharAmpliada();
        _leitura?.Cancel();
        _miniaturas.Dispose();
        _celular?.Dispose();
    }

    // Concorrente para que dê para trocar de origem enquanto outra ainda está sendo lida.
    [RelayCommand(CanExecute = nameof(Livre), AllowConcurrentExecutions = true)]
    private async Task EscolherTipo(TipoOrigem tipo)
    {
        _tipoEscolhidoPelaPessoa = true;
        if (tipo == Tipo)
        {
            return;
        }

        Tipo = tipo;
        if (NoComputador && !Directory.Exists(_preferencias.PastaOrigem))
        {
            _preferencias.PastaOrigem = PerguntarOrigem();
            OnPropertyChanged(nameof(Dica));
        }

        await AbrirAsync(OrigemAtual());
    }

    [RelayCommand(CanExecute = nameof(Livre), AllowConcurrentExecutions = true)]
    private async Task EscolherMidia(TipoMidia midia)
    {
        if (midia != Midia)
        {
            Midia = midia;
            OnPropertyChanged(nameof(Dica));
            await AbrirAsync(OrigemAtual());
        }
    }

    [RelayCommand(CanExecute = nameof(Livre), AllowConcurrentExecutions = true)]
    private async Task EscolherOrigem()
    {
        if (PerguntarOrigem() is { } escolhida)
        {
            _preferencias.PastaOrigem = escolhida;
            OnPropertyChanged(nameof(Dica));
            await AbrirAsync(OrigemAtual());
        }
    }

    [RelayCommand(CanExecute = nameof(Livre), AllowConcurrentExecutions = true)]
    private Task Atualizar() => AbrirAsync(OrigemAtual());

    [RelayCommand(CanExecute = nameof(Livre))]
    private void MostrarComo(ModoGaleria modo) => EmLista = modo == ModoGaleria.Lista;

    [RelayCommand(CanExecute = nameof(Livre))]
    private void SelecionarNovas() => Selecionar(_fotos.Where(f => !f.NoComputador && NoPeriodo(f)), true);

    [RelayCommand(CanExecute = nameof(Livre))]
    private void Limpar() => Selecionar(_fotos, false);

    // Recebe object, e não LinhaDia: ao rolar, a lista reaproveita a linha do dia para uma fileira de
    // fotos, e por um instante o botão entrega o item errado. Um parâmetro tipado lançaria exceção.
    [RelayCommand(CanExecute = nameof(Livre))]
    private void AlternarDia(object? linha)
    {
        if (linha is LinhaDia dia)
        {
            Selecionar(dia.Fotos, !dia.TodasSelecionadas);
        }
    }

    /// <summary>Parte do dia escolhido, se houver, para a pessoa só precisar alargar o período.</summary>
    [RelayCommand(CanExecute = nameof(Livre))]
    private void BuscarPeriodo()
    {
        var dia = Filtro == FiltroData.Dia ? DataInicial : null;
        Buscar(FiltroData.Periodo, dia, dia);
    }

    /// <summary>Muda a busca de uma vez: um passo intermediário tiraria fotos da seleção sem necessidade.</summary>
    private void Buscar(FiltroData filtro, DateTime? inicio, DateTime? fim)
    {
        _mudandoBusca = true;
        Filtro = filtro;
        DataInicial = inicio;
        DataFinal = fim;
        _mudandoBusca = false;
        Refazer();
    }

    [RelayCommand]
    private void Ampliar(FotoViewModel? foto)
    {
        if (foto is not null && _celular is { } origem && !Copiando)
        {
            FecharAmpliada();
            Ampliada = new AmpliacaoViewModel(origem, [.. _dias.SelectMany(d => d.Fotos)], foto, FecharAmpliada);
        }
    }

    private void FecharAmpliada()
    {
        if (Ampliada is not { } ampliada)
        {
            return;
        }

        // Os detalhes acompanham a última foto vista em tamanho grande.
        Detalhada = ampliada.Foto;
        ampliada.Dispose();
        Ampliada = null;
    }

    [RelayCommand(CanExecute = nameof(Livre))]
    private void ProcurarPasta()
    {
        if (_seletorPasta.Escolher($"Salvar {Palavras.Os} {Palavras.Plural} em", Pasta) is { } escolhida)
        {
            Pasta = escolhida;
        }
    }

    private bool PodeDescarregar() => !Copiando && _celular is not null && Selecionadas.Any();

    [RelayCommand(CanExecute = nameof(PodeDescarregar))]
    private async Task Descarregar()
    {
        var celular = _celular!;
        var pasta = Pasta.Trim();
        if (!Path.IsPathFullyQualified(pasta))
        {
            Nota = @"Informe a pasta completa, como D:\Fotos\Celular.";
            return;
        }

        var porFoto = Selecionadas.ToDictionary(f => f.Foto);
        var total = porFoto.Count;
        using var copia = _copia = new CancellationTokenSource();
        Copiando = true;
        Percentual = 0;
        Nota = $"Copiando 1 de {total}";
        TextoBotao = "Copiando…";

        var copiadas = 0;
        var existentes = 0;
        string? primeiroErro = null;
        var falhas = 0;
        var progresso = new Progress<ProgressoCopia>(p =>
        {
            if (!Copiando)
            {
                return;
            }

            Nota = $"Copiando {Math.Min(p.Concluidas + 1, p.Total)} de {p.Total}";
        });

        // A barra anda por bytes: um vídeo grande avança aos poucos, e não de uma vez no fim.
        var totalBytes = Math.Max(1, porFoto.Keys.Sum(f => f.Tamanho));
        var bytes = new Progress<long>(b =>
        {
            if (Copiando)
            {
                Percentual = Math.Min(100, 100.0 * b / totalBytes);
            }
        });

        var registro = new RegistroCopia(progresso, p =>
        {
            switch (p.Ultimo.Situacao)
            {
                case SituacaoCopia.Copiada:
                    copiadas++;
                    break;
                case SituacaoCopia.JaExistia:
                    existentes++;
                    break;
                default:
                    falhas++;
                    primeiroErro ??= $"{p.Ultimo.Foto.Nome}: {p.Ultimo.Erro}";
                    break;
            }
        });

        string final;
        try
        {
            await Task.Run(() => Descarregador.DescarregarAsync(celular, [.. porFoto.Keys], pasta, registro, bytes, copia.Token));
            final = TextoFinal(copiadas, existentes, falhas, primeiroErro, pasta);
        }
        catch (OperationCanceledException)
        {
            final = $"Cópia cancelada. {Palavras.Contar(copiadas, "copiad")} antes disso.";
        }
        catch (Exception ex)
        {
            final = $"{ex.Message} {Palavras.Contar(copiadas, "copiad")} antes disso.";
        }
        finally
        {
            _copia = null;
        }

        // As que já estão na pasta saem da seleção; as que falharam continuam marcadas para nova tentativa.
        MarcarNoComputador();
        Selecionar(porFoto.Values.Where(f => f.NoComputador), false);
        if (SoNovas)
        {
            MontarLinhas();
        }

        Copiando = false;
        Percentual = falhas == 0 && copiadas + existentes == total ? 100 : 0;
        AtualizarTextos();
        Nota = final;
    }

    [RelayCommand(CanExecute = nameof(Copiando))]
    private void Cancelar() => _copia?.Cancel();

    private string TextoFinal(int copiadas, int existentes, int falhas, string? erro, string pasta)
    {
        var partes = new List<string> { $"{Palavras.Contar(copiadas, "copiad")} para {pasta}." };
        if (existentes > 0)
        {
            partes.Add($"{Contar(existentes, "já estava", "já estavam")} lá.");
        }

        if (falhas > 0)
        {
            partes.Add($"{Contar(falhas, $"não pôde ser {Palavras.Flexionar("copiad")}", $"não puderam ser {Palavras.Flexionar("copiad", plural: true)}")} ({erro}).");
        }

        return string.Join(" ", partes);
    }

    private static string Contar(int n, string singular, string plural) =>
        n.ToString(Portugues) + " " + (n == 1 ? singular : plural);

    private string? PerguntarOrigem() =>
        _seletorPasta.Escolher($"Buscar {Palavras.Plural} em", _preferencias.PastaOrigem);

    private OrigemInfo? OrigemAtual() => NoComputador
        ? _preferencias.PastaOrigem is { } pasta ? PastaComputador.Descrever(pasta) : null
        : _conectados.FirstOrDefault(c => c.Tipo == Tipo);

    private async Task AbrirAsync(OrigemInfo? info)
    {
        FecharAmpliada();
        _leitura?.Cancel();
        _miniaturas.Parar();
        _celular?.Dispose();
        _celular = null;
        _idAberto = info?.Id;
        _fotos = [];
        MontarDatas();
        MontarLinhas();
        AtualizarTextos();
        Percentual = 0;
        Nota = NotaPadrao;

        if (info is null)
        {
            _leitura = null;
            MostrarSemOrigem();
            return;
        }

        var leitura = _leitura = new CancellationTokenSource();
        MostrarAviso($"Lendo {Palavras.Os} {Palavras.Plural}…", info.Nome);
        var midia = Midia;
        IOrigemFotos? celular = null;
        try
        {
            celular = info.Tipo == TipoOrigem.Computador
                ? new PastaComputador(info, MiniaturaDoWindows.Obter)
                : await _servico.ConectarAsync(info, leitura.Token);
            leitura.Token.ThrowIfCancellationRequested();
            _celular = celular;

            var encontradas = new Progress<int>(n =>
            {
                if (_leitura == leitura && _fotos.Count == 0)
                {
                    AvisoTexto = $"{Palavras.Contar(n, "encontrad")} até agora";
                }
            });
            var fotos = await celular.ListarAsync(midia, encontradas, leitura.Token);
            leitura.Token.ThrowIfCancellationRequested();

            _miniaturas.Iniciar(celular);
            var etiqueta = NoComputador ? "Já no destino" : "Já no computador";
            _fotos = [.. fotos.Select(f => new FotoViewModel(f, etiqueta, _miniaturas, AoMudarSelecao))];
            Ordenar();
            MarcarNoComputador();
            MontarDatas();
            if (Filtro is FiltroData.Dia or FiltroData.SemData && DataEscolhida is null)
            {
                // O dia buscado não existe nesta origem e não apareceria marcado no painel de datas.
                Buscar(FiltroData.Todas, null, null);
            }

            MontarLinhas();
            AtualizarTextos();
            if (_fotos.Count == 0 && NoComputador)
            {
                MostrarAviso($"{Palavras.Nenhum} {Palavras.Singular} nesta pasta", "A busca inclui as subpastas. Escolha outra pasta para continuar.");
            }
            else if (_fotos.Count == 0)
            {
                MostrarAviso(
                    $"O celular está ligado, mas não mostrou {Palavras.Nenhum.ToLower(Portugues)} {Palavras.Singular}",
                    Dica + " Depois, use “Atualizar”.");
            }
        }
        catch (OperationCanceledException) when (leitura.IsCancellationRequested)
        {
            // Outro aparelho foi escolhido, ou este foi retirado.
            celular?.Dispose();
        }
        catch (Exception ex)
        {
            if (_leitura == leitura)
            {
                MostrarAviso($"Não foi possível ler {Palavras.Os} {Palavras.Plural}", $"{Dica} Depois, use “Atualizar”. ({ex.Message})");
            }
        }
    }

    private void MostrarSemOrigem() => MostrarAviso(
        Tipo switch
        {
            TipoOrigem.IPhone => "Ligue o iPhone pelo cabo USB",
            TipoOrigem.Android => "Ligue o Android pelo cabo USB",
            _ => "Escolha uma pasta do computador",
        },
        NoComputador ? $"Use “Escolher pasta…” para buscar {Palavras.Os} {Palavras.Plural}." : Dica);

    private void MostrarAviso(string titulo, string texto)
    {
        AvisoTitulo = titulo;
        AvisoTexto = texto;
    }

    private void MarcarNoComputador()
    {
        var indice = IndicePasta.Ler(Pasta.Trim());
        foreach (var foto in _fotos)
        {
            foto.NoComputador = indice.Contem(foto.Foto);
        }
    }

    /// <summary>Ordena por data; as fotos sem data ficam sempre no fim.</summary>
    private void Ordenar()
    {
        var comDataPrimeiro = _fotos.OrderBy(f => f.Foto.Data is null);
        _fotos = [.. MaisAntigasPrimeiro
            ? comDataPrimeiro.ThenBy(f => f.Foto.Data)
            : comDataPrimeiro.ThenByDescending(f => f.Foto.Data)];
    }

    private void MontarDatas() => Datas = _fotos.Count == 0
        ? []
        :
        [
            new DataDaLista(FiltroData.Todas, null, "Todas as datas", _fotos.Count.ToString(Portugues), Palavras.Contar(_fotos.Count)),
            .. _fotos.GroupBy(f => f.Foto.Data?.Date).Select(g => new DataDaLista(
                g.Key is null ? FiltroData.SemData : FiltroData.Dia,
                g.Key,
                g.Key?.ToString("dd/MM/yyyy", Portugues) ?? "Sem data",
                g.Count().ToString(Portugues),
                Palavras.Contar(g.Count()))),
        ];

    private bool NoPeriodo(FotoViewModel foto)
    {
        if (Filtro == FiltroData.SemData)
        {
            return foto.Foto.Data is null;
        }

        var inicio = DataInicial?.Date;
        var fim = Filtro == FiltroData.Dia ? inicio : DataFinal?.Date;
        if (Filtro == FiltroData.Todas || (inicio is null && fim is null))
        {
            return true;
        }

        if (foto.Foto.Data?.Date is not { } dia)
        {
            return false;
        }

        // Datas invertidas valem como o mesmo período.
        if (inicio > fim)
        {
            (inicio, fim) = (fim, inicio);
        }

        return (inicio is null || dia >= inicio) && (fim is null || dia <= fim);
    }

    private bool Visivel(FotoViewModel foto) => (!SoNovas || !foto.NoComputador) && NoPeriodo(foto);

    private void Refazer()
    {
        if (_mudandoBusca)
        {
            return;
        }

        MontarLinhas();
        AtualizarTextos();
    }

    private void MontarLinhas()
    {
        // Só se copia o que está à vista: o que o filtro esconde sai da seleção.
        if (_fotos.Any(f => f.Selecionada && !Visivel(f)))
        {
            Selecionar(_fotos.Where(f => !Visivel(f)), false);
        }

        var linhas = new List<LinhaGaleria>();
        _dias = [.. _fotos
            .Where(Visivel)
            .GroupBy(f => f.Foto.Data?.Date)
            .Select(g => new LinhaDia(g.Key, [.. g], Palavras))];
        foreach (var dia in _dias)
        {
            linhas.Add(dia);
            linhas.AddRange(dia.Fotos.Chunk(_colunas).Select(c => EmLista ? (LinhaGaleria)new LinhaNomes(c) : new LinhaFotos(c)));
        }

        Linhas = linhas;
        if (Detalhada is null || !_dias.Any(d => d.Fotos.Contains(Detalhada)))
        {
            Detalhada = _dias.FirstOrDefault()?.Fotos[0];
        }

        if (linhas.Count > 0)
        {
            MostrarAviso("", "");
        }
        else if (_fotos.Count > 0 && !_fotos.Any(NoPeriodo))
        {
            MostrarAviso(
                $"{Palavras.Nenhum} {Palavras.Singular} neste {(Filtro == FiltroData.Dia ? "dia" : "período")}",
                "Escolha outra data ou mude a busca para “Todas as datas”.");
        }
        else if (_fotos.Count > 0 && Filtro != FiltroData.Todas)
        {
            MostrarAviso(
                $"{Palavras.Nenhum} {Palavras.Singular} {Palavras.Flexionar("nov")}",
                $"{Palavras.TodosOs} {Palavras.Plural} destas datas já estão na pasta de destino.");
        }
        else if (_fotos.Count > 0)
        {
            MostrarAviso(
                $"{Palavras.Nenhum} {Palavras.Singular} {Palavras.Flexionar("nov")}",
                $"{Palavras.TodosOs} {Palavras.Plural} já estão na pasta de destino.");
        }
    }

    private void Selecionar(IEnumerable<FotoViewModel> fotos, bool selecionada)
    {
        _alterandoVarias = true;
        foreach (var foto in fotos.ToList())
        {
            foto.Selecionada = selecionada;
        }

        _alterandoVarias = false;
        foreach (var dia in _dias)
        {
            dia.Atualizar();
        }

        AoMudarQuantidade();
    }

    private void AoMudarSelecao(FotoViewModel foto)
    {
        if (_alterandoVarias)
        {
            return;
        }

        _dias.FirstOrDefault(d => d.Fotos.Contains(foto))?.Atualizar();
        AoMudarQuantidade();
    }

    private void AoMudarQuantidade()
    {
        if (!Copiando)
        {
            Percentual = 0;
            Nota = NotaPadrao;
        }

        AtualizarTextos();
    }

    private void AtualizarTextos()
    {
        var quantidade = Selecionadas.Count();
        var megas = Selecionadas.Sum(f => f.Foto.Tamanho) / 1_000_000.0;
        Resumo = quantidade == 0
            ? $"{Palavras.Nenhum} {Palavras.Singular} {Palavras.Flexionar("selecionad")}"
            : $"{Palavras.Contar(quantidade, "selecionad")} ({megas.ToString("N1", Portugues)} MB)";
        if (!Copiando)
        {
            TextoBotao = quantidade == 0 ? Verbo : $"{Verbo} {Palavras.Contar(quantidade)}";
        }

        var noPeriodo = _fotos.Where(NoPeriodo).ToList();
        var novas = noPeriodo.Count(f => !f.NoComputador);
        var parte = noPeriodo.Count == _fotos.Count ? "" : noPeriodo.Count.ToString(Portugues) + " de ";
        Titulo = _fotos.Count == 0
            ? ""
            : $"{parte}{Palavras.Contar(_fotos.Count)} {Local}, {Contar(novas, Palavras.Flexionar("nov"), Palavras.Flexionar("nov", plural: true))}";
        DescarregarCommand.NotifyCanExecuteChanged();
    }

    partial void OnDetalhadaChanged(FotoViewModel? oldValue, FotoViewModel? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.EmDetalhe = false;
        }

        if (newValue is not null)
        {
            newValue.EmDetalhe = true;
        }
    }

    partial void OnSoNovasChanged(bool value) => Refazer();

    partial void OnFiltroChanged(FiltroData value) => Refazer();

    partial void OnDataInicialChanged(DateTime? value) => Refazer();

    partial void OnDataFinalChanged(DateTime? value) => Refazer();

    partial void OnEmListaChanged(bool value)
    {
        _preferencias.EmLista = value;
        CalcularColunas();
        MontarLinhas();
    }

    partial void OnMaisAntigasPrimeiroChanged(bool value)
    {
        _preferencias.MaisAntigasPrimeiro = value;
        Ordenar();
        MontarDatas();
        MontarLinhas();
    }

    partial void OnPastaChanged(string value)
    {
        _preferencias.Pasta = value;
        MarcarNoComputador();
        MontarLinhas();
        AtualizarTextos();
    }

    /// <summary>Conta os resultados na ordem em que ocorrem e repassa o andamento para a tela.</summary>
    private sealed class RegistroCopia(IProgress<ProgressoCopia> tela, Action<ProgressoCopia> contar)
        : IProgress<ProgressoCopia>
    {
        public void Report(ProgressoCopia value)
        {
            contar(value);
            tela.Report(value);
        }
    }
}
