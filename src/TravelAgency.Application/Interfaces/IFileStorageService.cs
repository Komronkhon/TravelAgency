namespace TravelAgency.Application.Interfaces;

public interface IFileStorageService
{
    Task UploadAsync(Stream fileStream, string storageKey, string contentType, CancellationToken ct = default);
    Task<Stream> DownloadAsync(string storageKey, CancellationToken ct = default);
}
