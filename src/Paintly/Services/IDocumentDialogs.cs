namespace Paintly.Services;
public enum SaveDecision { Cancel, Discard, Save }
public sealed record NewDocumentOptions(int Width, int Height, bool Transparent);
public interface IDocumentDialogs
{
    Task<NewDocumentOptions?> NewDocumentAsync();
    Task<string?> OpenPathAsync();
    Task<string?> SavePathAsync(string suggestedName);
    Task<SaveDecision> ConfirmChangesAsync();
    Task ShowErrorAsync(string message);
    Task<NewDocumentOptions?> ResizeAsync(int width,int height) => Task.FromResult<NewDocumentOptions?>(null);
    Task SetClipboardImageAsync(byte[] png) => Task.FromException(new NotSupportedException("Schowek jest niedostępny."));
    Task<byte[]?> GetClipboardImageAsync() => Task.FromResult<byte[]?>(null);
}

