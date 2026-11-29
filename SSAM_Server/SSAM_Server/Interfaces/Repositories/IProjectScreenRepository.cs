using SSAM_Server.Models;

namespace SSAM_Server.Interfaces.Repositories;

public interface IProjectScreenRepository
{
    Task<List<ProjectScreen>> ListByProjectAsync(long projectId, CancellationToken ct = default);
    Task<ProjectScreen?> GetByIdAsync(long projectId, long screenId, bool track = true, CancellationToken ct = default);
    Task<ProjectScreen> GetWithDetailsAsync(long screenId, CancellationToken ct = default);
    Task<List<ProjectScreen>> ListWithDetailsByIdsAsync(IReadOnlyCollection<long> screenIds, CancellationToken ct = default);
    Task<bool> DocumentExistsInProjectAsync(long projectId, long documentId, CancellationToken ct = default);
    Task<List<DocumentNode>> ListDocumentsByIdsAsync(long projectId, IReadOnlyCollection<long> docIds, CancellationToken ct = default);
    Task<List<RequirementItem>> ListRequirementsByVersionIdsAsync(IReadOnlyCollection<long> versionIds, CancellationToken ct = default);
    Task<List<(long Id, string Code, long ModuleId)>> ListAffectedActiveTestCasesAsync(
        long projectId,
        long documentId,
        IReadOnlyCollection<string>? filterReqUids,
        CancellationToken ct = default);
    Task<List<long>> ListModuleAssigneeIdsAsync(IReadOnlyCollection<long> moduleIds, CancellationToken ct = default);
    Task<List<long>> ListActiveProjectMemberIdsAsync(long projectId, CancellationToken ct = default);
    Task AddAsync(ProjectScreen entity, CancellationToken ct = default);
    void Remove(ProjectScreen entity);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
