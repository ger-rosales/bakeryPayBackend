namespace BakeryPay.Backend.Shared.Common;

public class ServiceResult<T>
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }
    public ServiceErrorCode ErrorCode { get; init; } = ServiceErrorCode.None;

    public static ServiceResult<T> Ok(T data, string message = "") =>
        new()
        {
            Success = true,
            Message = message,
            Data = data,
            ErrorCode = ServiceErrorCode.None
        };

    public static ServiceResult<T> Fail(string message, ServiceErrorCode errorCode = ServiceErrorCode.Validation) =>
        new()
        {
            Success = false,
            Message = message,
            ErrorCode = errorCode
        };
}
