namespace FotosCelular.Core;

public enum TipoOrigem
{
    Android,
    IPhone,
    Computador,
}

/// <summary>O que se busca na origem. Um vídeo também é representado por <see cref="Foto"/>.</summary>
public enum TipoMidia
{
    Imagem,
    Video,
}

/// <summary>De onde vêm as fotos: um celular ligado ou uma pasta do computador.</summary>
public sealed record OrigemInfo(string Id, string Nome, TipoOrigem Tipo);

/// <summary>Uma imagem ou um vídeo que está na origem.</summary>
/// <param name="Id">Identificador do arquivo na origem.</param>
/// <param name="Nome">Nome do arquivo.</param>
/// <param name="Data">Quando a foto foi tirada, ou nulo se a origem não informar.</param>
/// <param name="Tamanho">Tamanho em bytes informado pela origem.</param>
public sealed record Foto(string Id, string Nome, DateTime? Data, long Tamanho);
