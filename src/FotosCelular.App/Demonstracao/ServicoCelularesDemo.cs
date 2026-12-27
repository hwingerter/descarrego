using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FotosCelular.Core;

namespace FotosCelular.App.Demonstracao;

/// <summary>
/// Dois celulares fictícios, com imagens geradas na hora, para ver a tela sem aparelho.
/// Usado somente quando o programa é aberto com a opção --demo.
/// </summary>
public sealed class ServicoCelularesDemo : IServicoCelulares
{
    private static readonly OrigemInfo[] Aparelhos =
    [
        new("demo-android", "Android de demonstração", TipoOrigem.Android),
        new("demo-iphone", "iPhone de demonstração", TipoOrigem.IPhone),
    ];

    public Task<IReadOnlyList<OrigemInfo>> ListarAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<OrigemInfo>>(Aparelhos);

    public Task<IOrigemFotos> ConectarAsync(OrigemInfo celular, CancellationToken ct) =>
        Task.FromResult<IOrigemFotos>(new CelularDemo(celular));

    private sealed class CelularDemo(OrigemInfo info) : IOrigemFotos
    {
        private const int Quantidade = 400;

        private readonly byte[][] _paisagens = new byte[12][];
        private readonly Dictionary<string, byte[]> _imagens = [];

        public OrigemInfo Info { get; } = info;

        public bool Responde() => true;

        public Task<IReadOnlyList<Foto>> ListarAsync(
            TipoMidia midia, IProgress<int>? encontradas, CancellationToken ct) =>
            Task.Run<IReadOnlyList<Foto>>(() =>
            {
                var video = midia == TipoMidia.Video;
                var quantidade = video ? Quantidade / 8 : Quantidade;
                var fotos = new List<Foto>(quantidade);
                var data = DateTime.Today.AddDays(-1).AddHours(21);
                for (var i = 0; i < quantidade; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var id = i.ToString(CultureInfo.InvariantCulture);
                    var nome = Info.Tipo == TipoOrigem.IPhone
                        ? $"IMG_{2087 - i}.{(video ? "MOV" : "JPG")}"
                        : data.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + (video ? ".mp4" : ".jpg");
                    _imagens[id] = _paisagens[i % _paisagens.Length] ??= Desenhar(i);
                    fotos.Add(new Foto(id, nome, data, _imagens[id].Length));
                    data = i % 9 == 8 ? data.Date.AddDays(-3).AddHours(20) : data.AddMinutes(-43);
                }

                return fotos;
            }, ct);

        public async Task<byte[]?> ObterMiniaturaAsync(Foto foto, CancellationToken ct)
        {
            await Task.Delay(15, ct).ConfigureAwait(false);
            return _imagens[foto.Id];
        }

        public async Task CopiarAsync(Foto foto, Stream destino, CancellationToken ct)
        {
            await Task.Delay(300, ct).ConfigureAwait(false);
            await destino.WriteAsync(_imagens[foto.Id], ct).ConfigureAwait(false);
        }

        public void Dispose()
        {
        }

        /// <summary>Uma paisagem simples: céu em degradê, sol e duas serras.</summary>
        private static byte[] Desenhar(int semente)
        {
            const int largura = 320;
            const int altura = 240;
            var pixels = new byte[largura * altura * 3];
            var matiz = semente * 47 % 360;
            var solX = 40 + semente * 71 % 240;
            for (var y = 0; y < altura; y++)
            {
                for (var x = 0; x < largura; x++)
                {
                    var serraFundo = 130 + 28 * Math.Sin((x + semente * 31) / 38.0);
                    var serraFrente = 175 + 20 * Math.Sin((x + semente * 53) / 55.0);
                    var noSol = (x - solX) * (x - solX) + (y - 60) * (y - 60) < 22 * 22;
                    var cor = y > serraFrente ? Cor(matiz + 150, 0.35, 0.32)
                        : y > serraFundo ? Cor(matiz + 170, 0.30, 0.52)
                        : noSol ? Color.FromRgb(255, 240, 200)
                        : Cor(matiz, 0.45, 0.62 + 0.25 * y / altura);
                    var i = (y * largura + x) * 3;
                    (pixels[i], pixels[i + 1], pixels[i + 2]) = (cor.R, cor.G, cor.B);
                }
            }

            var imagem = BitmapSource.Create(largura, altura, 96, 96, PixelFormats.Rgb24, null, pixels, largura * 3);
            var codificador = new JpegBitmapEncoder { QualityLevel = 85 };
            codificador.Frames.Add(BitmapFrame.Create(imagem));
            using var memoria = new MemoryStream();
            codificador.Save(memoria);
            return memoria.ToArray();
        }

        private static Color Cor(double matiz, double saturacao, double luz)
        {
            byte Canal(double n)
            {
                var k = (n + matiz / 30) % 12;
                var a = saturacao * Math.Min(luz, 1 - luz);
                return (byte)(255 * (luz - a * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1))));
            }

            return Color.FromRgb(Canal(0), Canal(8), Canal(4));
        }
    }
}
