namespace RoomieMatch.Application.Common;

public sealed record Result<T>(bool IsSuccess, T? Value, string? ErrorCode, string? ErrorMessage, int StatusCode = 200)
{
    public static Result<T> Ok(T value, int statusCode = 200) =>
        new(true, value, null, null, statusCode);

    public static Result<T> Fail(string errorCode, string errorMessage, int statusCode = 400) =>
        new(false, default, errorCode, errorMessage, statusCode);
}
