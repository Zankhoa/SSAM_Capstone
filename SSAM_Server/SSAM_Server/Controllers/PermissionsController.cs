using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SSAM_Server.DTOs.Common;
using SSAM_Server.DTOs.Roles;
using SSAM_Server.Interfaces.Repositories;

namespace SSAM_Server.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/permissions")]
public class PermissionsController : ControllerBase
{
    private readonly IRoleRepository _roleRepository;

    public PermissionsController(IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ItemsDto<PermissionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] string? scope, CancellationToken cancellationToken)
    {
        var items = await _roleRepository.ListPermissionsAsync(scope, cancellationToken);
        return Ok(new ItemsDto<PermissionDto>(items));
    }
}
