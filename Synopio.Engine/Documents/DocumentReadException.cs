namespace Synopio.Engine.Documents;

public sealed class DocumentReadException : Exception
{
    // Constructors
    public DocumentReadException()
    {
    }

    public DocumentReadException(string message)
        : base(message)
    {
    }

    public DocumentReadException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
