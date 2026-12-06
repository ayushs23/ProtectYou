using ProtectYou.Application.Claims;
using Microsoft.Extensions.Configuration;

namespace ProtectYou.Infrastructure.Storage;

public sealed class LocalAttachmentStorage(IConfiguration configuration) : IAttachmentStorage
{
    private readonly string _root = Path.GetFullPath(
        configuration["Storage:AttachmentPath"] ?? Path.Combine(AppContext.BaseDirectory, "App_Data", "attachments"));

    public async Task<StoredAttachment> SaveAsync(
        Guid claimId, string originalFileName, Stream content, CancellationToken cancellationToken)
    {
        var key = Path.Combine(claimId.ToString("N"), $"{Guid.NewGuid():N}.bin");
        var destination = Resolve(key);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        await using var target = new FileStream(
            destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        await content.CopyToAsync(target, cancellationToken);
        return new StoredAttachment(key);
    }

    public Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Stream file = new FileStream(
            Resolve(storageKey), FileMode.Open, FileAccess.Read, FileShare.Read, 81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult(file);
    }

    private string Resolve(string key)
    {
        var path = Path.GetFullPath(Path.Combine(_root, key));
        if (!path.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The attachment storage key is invalid.");
        return path;
    }
}
