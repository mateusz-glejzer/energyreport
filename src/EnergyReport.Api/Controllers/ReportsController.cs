using EnergyReport.Api.Services;
using EnergyReport.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace EnergyReport.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IEnergyReportService _service;

    public ReportsController(IEnergyReportService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> CreateReport([FromBody] CreateReportRequest request, CancellationToken ct)
    {
        var reportId = await _service.CreateReportAsync(request, ct);
        var statusUrl = Url.Action(nameof(GetStatus), new { id = reportId }) ?? $"/api/reports/{reportId}/status";

        return Accepted(statusUrl, new CreateReportResponse(reportId, statusUrl));
    }

    [HttpGet]
    public async Task<IActionResult> ListReports(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? email = null,
        [FromQuery] ReportStatus? status = null,
        CancellationToken ct = default)
    {
        return Ok(await _service.GetReportsAsync(page, pageSize, email, status, ct));
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> DownloadReport(Guid id, CancellationToken ct)
    {
        var download = await _service.GetReportDownloadAsync(id, ct);
        return download.Outcome switch
        {
            DownloadReportOutcome.NotFound => NotFound(new ApiErrorResponse($"Report '{id}' not found.")),
            DownloadReportOutcome.NotReady => Conflict(new ApiErrorResponse($"Report '{id}' has no downloadable file.")),
            DownloadReportOutcome.Expired => StatusCode(StatusCodes.Status410Gone,
                new ApiErrorResponse($"The download link for report '{id}' has expired.")),
            _ => File(download.File!.Content, download.File.ContentType, download.File.FileName)
        };
    }

    [HttpGet("{id:guid}/status")]
    public async Task<IActionResult> GetStatus(Guid id, CancellationToken ct)
    {
        var status = await _service.GetReportStatusAsync(id, ct);
        return status is null
            ? NotFound(new ApiErrorResponse($"Report '{id}' not found."))
            : Ok(status);
    }

    [HttpGet("{id:guid}/audit")]
    public async Task<IActionResult> GetAudit(Guid id, CancellationToken ct)
    {
        var audit = await _service.GetReportAuditAsync(id, ct);
        return audit is null
            ? NotFound(new ApiErrorResponse($"Report '{id}' not found."))
            : Ok(audit);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteReport(Guid id, CancellationToken ct)
    {
        var outcome = await _service.DeleteReportAsync(id, ct);
        return outcome switch
        {
            DeleteReportOutcome.NotFound => NotFound(new ApiErrorResponse($"Report '{id}' not found.")),
            DeleteReportOutcome.Conflict => Conflict(new ApiErrorResponse($"Report '{id}' is no longer PENDING.")),
            _ => Accepted(new ReportActionAcceptedResponse(id, "CancellationRequested"))
        };
    }

    [HttpPost("{id:guid}/send")]
    public async Task<IActionResult> SendReport(Guid id, [FromBody] SendReportRequest request, CancellationToken ct)
    {
        var outcome = await _service.SendReportAsync(id, request, ct);
        return outcome switch
        {
            SendReportOutcome.NotFound => NotFound(new ApiErrorResponse($"Report '{id}' not found.")),
            SendReportOutcome.Conflict => Conflict(new ApiErrorResponse($"Report '{id}' has no generated file to send yet.")),
            _ => Accepted(new ReportActionAcceptedResponse(id, "ResendRequested"))
        };
    }
}
