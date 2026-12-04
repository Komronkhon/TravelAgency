using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelAgency.Application.Documents;

namespace TravelAgency.Api.Controllers;

[ApiVersion(1.0)]
[Authorize]
public sealed class DocumentsController(IDocubinetApplicationService docubinetService) : ApiControllerBase
{
    [HttpPost("bookings/{bookingId:guid}/generate-voucher")]
    public async Task<IActionResult> GenerateVoucher(Guid bookingId, CancellationToken ct) =>
        FromResult(await docubinetService.GenerateBookingVoucherAsync(bookingId, ct));

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload(
        IFormFile file,
        [FromQuery] Guid? bookingId,
        [FromQuery] string category = "PassportScan",
        CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
            return BadRequest("Файл не выбран или пуст.");

        await using var stream = file.OpenReadStream();
        return FromResult(await docubinetService.UploadDocumentAsync(bookingId, stream, file.FileName, file.ContentType, category, ct));
    }

    [HttpGet("{documentId:guid}/download")]
    public async Task<IActionResult> Download(Guid documentId, CancellationToken ct)
    {
        var result = await docubinetService.DownloadDocumentAsync(documentId, ct);
        if (result.IsFailure)
            return Problem(result.Error);

        var (stream, fileName, contentType) = result.Value;
        return File(stream, contentType, fileName, enableRangeProcessing: true);
    }

    [HttpGet("bookings/{bookingId:guid}")]
    public async Task<IActionResult> GetByBooking(Guid bookingId, CancellationToken ct) =>
        Ok(await docubinetService.GetBookingDocumentsAsync(bookingId, ct));
}
