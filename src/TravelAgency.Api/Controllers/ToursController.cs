using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelAgency.Application.Tours;
using TravelAgency.Application.Tours.DTOs;

namespace TravelAgency.Api.Controllers;

[ApiVersion(1.0)]
public sealed class ToursController(ITourApplicationService tourService) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) => Ok(await tourService.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
        FromResult(await tourService.GetByIdAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = "Admin,Agent")]
    public async Task<IActionResult> Create([FromBody] CreateTourRequest request, CancellationToken ct)
    {
        var result = await tourService.CreateAsync(request, ct);
        return result.IsFailure
            ? Problem(result.Error)
            : CreatedAtAction(nameof(GetById), new { id = result.Value, version = "1" }, new { id = result.Value });
    }

    [HttpPost("{id:guid}/reserve")]
    public async Task<IActionResult> ReserveSeats(Guid id, [FromBody] ReserveSeatsRequest request, CancellationToken ct) =>
        FromResult(await tourService.ReserveSeatsAsync(id, request.SeatsCount, ct));
}
