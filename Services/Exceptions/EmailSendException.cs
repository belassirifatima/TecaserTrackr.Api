namespace TecaserTrackr.Api.Services.Exceptions;

public class EmailSendException : Exception
{
    public EmailSendException() { }

    public EmailSendException(string message) : base(message) { }

    public EmailSendException(string message, Exception innerException)
        : base(message, innerException) { }
}