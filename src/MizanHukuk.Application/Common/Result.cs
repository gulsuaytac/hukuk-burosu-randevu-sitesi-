namespace MizanHukuk.Application.Common;

/// <summary>Bir işlemin ya başarılı sonucunu ya da hata kodunu taşır; hata için istisna fırlatılmaz.</summary>
public readonly record struct Result<TValue, TError>
    where TError : struct, Enum
{
    private Result(TValue? value, TError? error)
    {
        Value = value;
        Error = error;
    }

    public TValue? Value { get; }
    public TError? Error { get; }
    public bool IsSuccess => Error is null;

    public static Result<TValue, TError> Success(TValue value) => new(value, null);
    public static Result<TValue, TError> Failure(TError error) => new(default, error);

    public static implicit operator Result<TValue, TError>(TValue value) => Success(value);
    public static implicit operator Result<TValue, TError>(TError error) => Failure(error);
}
