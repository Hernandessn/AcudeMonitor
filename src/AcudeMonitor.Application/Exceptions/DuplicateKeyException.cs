namespace AcudeMonitor.Application.Exceptions;

public sealed class DuplicateKeyException : Exception
{
    public DuplicateKeyException(
        string message, Exception? innerException = null) 
        : base(message, innerException)
    {
        
    }
}
