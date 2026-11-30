using SSAM_Server.Common;
using SSAM_Server.DTOs.Common;
using SSAM_Server.DTOs.Projects;

namespace SSAM_Server.Interfaces.Services;

public interface IProjectScreenService
{
    Task<ServiceResult<ItemsDto<ProjectScreenDto>>> ListAsync(long projectId, CancellationToken ct = default);
    Task<ServiceResult<ProjectScreenDto>> CreateAsync(long projectId, UpsertProjectScreenForm form, CancellationToken ct = default);
    Task<ServiceResult<ProjectScreenDto>> UpdateAsync(long projectId, long screenId, UpsertProjectScreenForm form, CancellationToken ct = default);
    Task<ServiceResult<(Stream Stream, string ContentType)>> GetImageAsync(long projectId, long screenId, CancellationToken ct = default);
    Task<ServiceResult> DeleteAsync(long projectId, long screenId, CancellationToken ct = default);
    Task<ServiceResult<GenerateLayoutResponseDto>> GenerateLayoutAsync(long projectId, GenerateLayoutRequestDto request, CancellationToken ct = default);
}
