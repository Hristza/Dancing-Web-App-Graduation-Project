namespace DancingWebApp.Services;

// Резултат от бизнес операция: успех или грешка с обяснение за потребителя.
public sealed record OperationResult(bool Succeeded, string? Error = null)
{
    public static OperationResult Ok() => new(true);

    public static OperationResult Fail(string error) => new(false, error);
}
