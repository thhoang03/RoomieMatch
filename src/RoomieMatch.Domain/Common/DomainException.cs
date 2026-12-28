namespace RoomieMatch.Domain.Common;

public sealed class DomainException : Exception
{
    public string Code { get; }
    public int HttpStatusCode { get; }

    public DomainException(string code, string message, int httpStatusCode = 400)
        : base(message)
    {
        Code = code;
        HttpStatusCode = httpStatusCode;
    }
}
