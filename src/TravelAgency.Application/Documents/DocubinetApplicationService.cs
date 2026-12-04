using System.Security.Cryptography;
using TravelAgency.Application.Interfaces;
using TravelAgency.Domain.Common;
using TravelAgency.Domain.Entities;
using TravelAgency.Domain.Enums;

namespace TravelAgency.Application.Documents;

public sealed record DocumentMetadataResponse(
    Guid Id, Guid? BookingId, string FileName, string ContentType, long SizeInBytes,
    string Category, string Sha256Checksum, DateTime UploadedAtUtc);

public sealed record FileDownloadResult(Stream Stream, string FileName, string ContentType);

public interface IDocubinetApplicationService
{
    Task<Result<DocumentMetadataResponse>> GenerateBookingVoucherAsync(Guid bookingId, CancellationToken ct = default);
    Task<Result<DocumentMetadataResponse>> UploadDocumentAsync(
        Guid? bookingId, Stream fileStream, string fileName, string contentType, string category, CancellationToken ct = default);
    Task<Result<FileDownloadResult>> DownloadDocumentAsync(Guid documentId, CancellationToken ct = default);
    Task<IReadOnlyList<DocumentMetadataResponse>> GetBookingDocumentsAsync(Guid bookingId, CancellationToken ct = default);
}

public sealed class DocubinetApplicationService(
    IBookingRepository bookingRepository,
    IDocumentRepository documentRepository,
    IFileStorageService fileStorage,
    IVoucherPdfGenerator pdfGenerator) : IDocubinetApplicationService
{
    private const string PdfContentType = "application/pdf";

    public async Task<Result<DocumentMetadataResponse>> GenerateBookingVoucherAsync(Guid bookingId, CancellationToken ct = default)
    {
        var booking = await bookingRepository.GetByIdAsync(bookingId, ct);
        if (booking?.Tour is null)
            return Result.Failure<DocumentMetadataResponse>(Error.NotFound("Booking.NotFound", $"Бронь с ID '{bookingId}' не найдена."));

        var pdf = pdfGenerator.GenerateVoucherPdf(booking, booking.Tour);
        var fileName = $"TourVoucher_{booking.Id.ToString()[..8].ToUpperInvariant()}.pdf";
        var storageKey = $"vouchers/{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid()}_{fileName}";

        using var stream = new MemoryStream(pdf);
        await fileStorage.UploadAsync(stream, storageKey, PdfContentType, ct);

        return await SaveAsync(new StoredDocument(
            booking.Id, fileName, PdfContentType, pdf.LongLength, storageKey,
            Convert.ToHexStringLower(SHA256.HashData(pdf)), DocumentCategory.BookingVoucher), ct);
    }

    public async Task<Result<DocumentMetadataResponse>> UploadDocumentAsync(
        Guid? bookingId, Stream fileStream, string fileName, string contentType, string category, CancellationToken ct = default)
    {
        if (!Enum.TryParse<DocumentCategory>(category, ignoreCase: true, out var docCategory))
            docCategory = DocumentCategory.PassportScan;

        using var buffer = new MemoryStream();
        await fileStream.CopyToAsync(buffer, ct);
        buffer.Position = 0;
        var sha256 = Convert.ToHexStringLower(await SHA256.HashDataAsync(buffer, ct));
        buffer.Position = 0;

        var safeFileName = Path.GetFileName(fileName);
        var storageKey = $"uploads/{docCategory.ToString().ToLowerInvariant()}/{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid()}_{safeFileName}";
        await fileStorage.UploadAsync(buffer, storageKey, contentType, ct);

        return await SaveAsync(new StoredDocument(
            bookingId, safeFileName, contentType, buffer.Length, storageKey, sha256, docCategory), ct);
    }

    public async Task<Result<FileDownloadResult>> DownloadDocumentAsync(Guid documentId, CancellationToken ct = default)
    {
        var doc = await documentRepository.GetByIdAsync(documentId, ct);
        if (doc is null)
            return Result.Failure<FileDownloadResult>(
                Error.NotFound("Document.NotFound", $"Документ с ID '{documentId}' не найден в архиве Docubinet."));

        return Result.Success(new FileDownloadResult(await fileStorage.DownloadAsync(doc.StorageKey, ct), doc.FileName, doc.ContentType));
    }

    public async Task<IReadOnlyList<DocumentMetadataResponse>> GetBookingDocumentsAsync(Guid bookingId, CancellationToken ct = default) =>
        (await documentRepository.GetByBookingIdAsync(bookingId, ct)).Select(ToResponse).ToList();

    private async Task<Result<DocumentMetadataResponse>> SaveAsync(StoredDocument document, CancellationToken ct)
    {
        await documentRepository.AddAsync(document, ct);
        await documentRepository.SaveChangesAsync(ct);
        return Result.Success(ToResponse(document));
    }

    private static DocumentMetadataResponse ToResponse(StoredDocument d) =>
        new(d.Id, d.BookingId, d.FileName, d.ContentType, d.SizeInBytes, d.Category.ToString(), d.Sha256Checksum, d.UploadedAtUtc);
}
