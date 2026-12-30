namespace ShopEase.Core.Models;

public sealed class CartOperationResult
{
    public bool Succeeded { get; init; }

    public string Message { get; init; } = string.Empty;

    public static CartOperationResult Success(string message) => new()
    {
        Succeeded = true,
        Message = message
    };

    public static CartOperationResult Failure(string message) => new()
    {
        Succeeded = false,
        Message = message
    };
}
