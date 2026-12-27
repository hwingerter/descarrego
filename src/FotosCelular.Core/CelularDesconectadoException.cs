namespace FotosCelular.Core;

public sealed class CelularDesconectadoException : Exception
{
    public CelularDesconectadoException()
        : base("O celular foi desconectado.")
    {
    }

    public CelularDesconectadoException(string message)
        : base(message)
    {
    }

    public CelularDesconectadoException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
