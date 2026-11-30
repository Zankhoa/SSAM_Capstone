using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSAM_Server.Common;
using SSAM_Server.DTOs.Common;
using SSAM_Server.DTOs.Projects;
using SSAM_Server.Interfaces.Services;

namespace SSAM_Server.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/projects/{projectId:long}/screens")]
public class ProjectScreensController : ControllerBase
{
    private readonly IProjectScreenService _screenService;

    public ProjectScreensController(IProjectScreenService screenService)
    {
        _screenService = screenService;
    }

    [HttpGet]
    public async Task<IActionResult> List(long projectId, CancellationToken ct)
    {
        var result = await _screenService.ListAsync(projectId, ct);
        return result.ToActionResult(this);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Create(long projectId, [FromForm] UpsertProjectScreenForm form, CancellationToken ct)
    {
        var result = await _screenService.CreateAsync(projectId, form, ct);
        return result.ToActionResult(this);
    }

    [HttpPatch("{screenId:long}")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Update(long projectId, long screenId, [FromForm] UpsertProjectScreenForm form, CancellationToken ct)
    {
        var result = await _screenService.UpdateAsync(projectId, screenId, form, ct);
        return result.ToActionResult(this);
    }

    [HttpGet("{screenId:long}/image")]
    public async Task<IActionResult> GetImage(long projectId, long screenId, CancellationToken ct)
    {
        var result = await _screenService.GetImageAsync(projectId, screenId, ct);
        if (!result.IsSuccess) return result.ToActionResult(this);

        var (stream, contentType) = result.Data;
        return File(stream, contentType);
    }

    [HttpDelete("{screenId:long}")]
    public async Task<IActionResult> Delete(long projectId, long screenId, CancellationToken ct)
    {
        var result = await _screenService.DeleteAsync(projectId, screenId, ct);
        return result.ToActionResult(this);
    }

    [HttpPost("generate-layout")]
    [RequestSizeLimit(21 * 1024 * 1024)]
    public async Task<IActionResult> GenerateLayout(long projectId, [FromForm] GenerateLayoutRequestDto request, CancellationToken ct)
    {
        var result = await _screenService.GenerateLayoutAsync(projectId, request, ct);
        return result.ToActionResult(this);
    }
}
