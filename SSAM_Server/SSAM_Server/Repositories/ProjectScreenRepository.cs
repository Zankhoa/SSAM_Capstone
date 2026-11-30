using Microsoft.EntityFrameworkCore;
using SSAM_Server.Data;
using SSAM_Server.Interfaces.Repositories;
using SSAM_Server.Models;

namespace SSAM_Server.Repositories;

public class ProjectScreenRepository : IProjectScreenRepository
{
    private readonly AppDbContext _db;

    public ProjectScreenRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<ProjectScreen>> ListByProjectAsync(long projectId, CancellationToken ct = default)
        => _db.ProjectScreens
            .AsNoTracking()
            .Include(s => s.Document)
            .Include(s => s.CreatedBy)
            .Where(s => s.ProjectId == projectId)
            .OrderByDescending(s => s.UpdatedAt)
            .ToListAsync(ct);

    public Task<ProjectScreen?> GetByIdAsync(long projectId, long screenId, bool track = true, CancellationToken ct = default)
    {
        var query = track ? _db.ProjectScreens : _db.ProjectScreens.AsNoTracking();
        return query.FirstOrDefaultAsync(s => s.Id == screenId && s.ProjectId == projectId, ct);
    }

    public Task<ProjectScreen> GetWithDetailsAsync(long screenId, CancellationToken ct = default)
        => _db.ProjectScreens
            .AsNoTracking()
            .Include(s => s.Document)
            .Include(s => s.CreatedBy)
            .FirstAsync(s => s.Id == screenId, ct);

    public Task<List<ProjectScreen>> ListWithDetailsByIdsAsync(IReadOnlyCollection<long> screenIds, CancellationToken ct = default)
        => _db.ProjectScreens
            .AsNoTracking()
            .Include(s => s.Document)
            .Include(s => s.CreatedBy)
            .Where(s => screenIds.Contains(s.Id))
            .ToListAsync(ct);

    public Task<bool> DocumentExistsInProjectAsync(long projectId, long documentId, CancellationToken ct = default)
        => _db.DocumentNodes
            .AsNoTracking()
            .AnyAsync(d => d.Id == documentId && d.ProjectId == projectId && !d.IsDeleted, ct);

    public Task<List<DocumentNode>> ListDocumentsByIdsAsync(long projectId, IReadOnlyCollection<long> docIds, CancellationToken ct = default)
        => _db.DocumentNodes
            .AsNoTracking()
            .Where(d => d.ProjectId == projectId && docIds.Contains(d.Id) && !d.IsDeleted)
            .ToListAsync(ct);

    public Task<List<RequirementItem>> ListRequirementsByVersionIdsAsync(IReadOnlyCollection<long> versionIds, CancellationToken ct = default)
        => _db.RequirementItems
            .AsNoTracking()
            .Where(r => versionIds.Contains(r.VersionId))
            .OrderBy(r => r.Id)
            .ToListAsync(ct);

    public async Task<List<(long Id, string Code, long ModuleId)>> ListAffectedActiveTestCasesAsync(
        long projectId,
        long documentId,
        IReadOnlyCollection<string>? filterReqUids,
        CancellationToken ct = default)
    {
        var linkQuery = _db.TestCaseRequirementLinks
            .AsNoTracking()
            .Include(l => l.TestCase)
                .ThenInclude(tc => tc.Plan)
            .Where(l => l.DocumentId == documentId &&
                        l.TestCase.Plan.ProjectId == projectId &&
                        l.TestCase.Status == TestCaseStatuses.Active);

        if (filterReqUids != null && filterReqUids.Count > 0)
        {
            var upperUids = filterReqUids.Select(u => u.ToUpperInvariant()).ToList();
            linkQuery = linkQuery.Where(l => upperUids.Contains(l.ReqUid.ToUpper()));
        }

        var rows = await linkQuery
            .Select(l => new { l.TestCase.Id, l.TestCase.Code, l.TestCase.ModuleId })
            .Distinct()
            .ToListAsync(ct);

        return rows.Select(r => (r.Id, r.Code, r.ModuleId)).ToList();
    }

    public Task<List<long>> ListModuleAssigneeIdsAsync(IReadOnlyCollection<long> moduleIds, CancellationToken ct = default)
        => _db.TestAssignments
            .AsNoTracking()
            .Where(a => moduleIds.Contains(a.ModuleId))
            .Select(a => a.AssigneeId)
            .Distinct()
            .ToListAsync(ct);

    public Task<List<long>> ListActiveProjectMemberIdsAsync(long projectId, CancellationToken ct = default)
        => _db.ProjectMembers
            .AsNoTracking()
            .Where(pm => pm.ProjectId == projectId && pm.IsActive)
            .Select(pm => pm.UserId)
            .Distinct()
            .ToListAsync(ct);

    public async Task AddAsync(ProjectScreen entity, CancellationToken ct = default)
        => await _db.ProjectScreens.AddAsync(entity, ct);

    public void Remove(ProjectScreen entity)
        => _db.ProjectScreens.Remove(entity);

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);
}
