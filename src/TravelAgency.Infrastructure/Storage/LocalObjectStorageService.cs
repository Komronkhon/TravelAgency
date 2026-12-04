using Microsoft.Extensions.Configuration;
using TravelAgency.Application.Interfaces;

namespace TravelAgency.Infrastructure.Storage;

public sealed class LocalObjectStorageService : IFileStorageService
{
    private const int BufferSize = 65536;
    private readonly string _root;

    public LocalObjectStorageService(IConfiguration configuration)
    {
        _root = Path.GetFullPath(configuration["StorageSettings:BucketPath"] ?? "App_Data/DocubinetBucket");
        Directory.CreateDirectory(_root);
    }

    public async Task UploadAsync(Stream fileStream, string storageKey, string contentType, CancellationToken ct = default)
    {
        var path = GetSafePath(storageKey);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, useAsync: true);
        await fileStream.CopyToAsync(output, ct);
    }

    public Task<Stream> DownloadAsync(string storageKey, CancellationToken ct = default)
    {
        var path = GetSafePath(storageKey);
        if (!File.Exists(path))
            throw new FileNotFoundException($"Объект с ключом '{storageKey}' не найден в бакете хранилища.");

        return Task.FromResult<Stream>(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, useAsync: true));
    }

    private string GetSafePath(string storageKey)
    {
        var path = Path.GetFullPath(Path.Combine(_root, storageKey.Replace('/', Path.DirectorySeparatorChar)));
        if (!path.StartsWith(_root, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Недопустимый ключ объекта хранилища.");
        return path;
    }
}
