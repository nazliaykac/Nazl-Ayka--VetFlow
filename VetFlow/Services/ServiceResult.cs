namespace VetFlow.Services;

public class ServiceResult
{
    public bool Succeeded { get; protected set; }
    public string? ErrorMessage { get; protected set; }

    public static ServiceResult Ok() => new() { Succeeded = true };
    public static ServiceResult Fail(string errorMessage) => new() { Succeeded = false, ErrorMessage = errorMessage };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; private set; }

    public static ServiceResult<T> Ok(T data) => new() { Succeeded = true, Data = data };
    public new static ServiceResult<T> Fail(string errorMessage) => new() { Succeeded = false, ErrorMessage = errorMessage };
}
