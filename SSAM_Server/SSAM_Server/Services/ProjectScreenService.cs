using System.Globalization;
using System.Text;
using System.Text.Json;
using SSAM_Server.Common;
using SSAM_Server.DTOs.Common;
using SSAM_Server.DTOs.Projects;
using SSAM_Server.Interfaces.Repositories;
using SSAM_Server.Interfaces.Services;
using SSAM_Server.Models;
using SSAM_Server.Security;
using SSAM_Server.Services.Common;

namespace SSAM_Server.Services;

public class ProjectScreenService : IProjectScreenService
{
    private static readonly string[] ViewScreenPermissions =
    {
        PermissionKeys.ProjectView,
        PermissionKeys.FigmaCreate,
        PermissionKeys.FigmaUpdate,
        PermissionKeys.FigmaArchive
    };

    private const long MaxImageBytes = 20L * 1024 * 1024;

    private readonly IProjectScreenRepository _screenRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IProjectAccessGuard _accessGuard;
    private readonly INotificationService _notifications;
    private readonly IAiService _aiService;
    private readonly ILogger<ProjectScreenService> _logger;
    private readonly string _uploadRoot;

    public ProjectScreenService(
        IProjectScreenRepository screenRepository,
        ICurrentUser currentUser,
        IProjectAccessGuard accessGuard,
        INotificationService notifications,
        IAiService aiService,
        ILogger<ProjectScreenService> logger,
        IConfiguration configuration)
    {
        _screenRepository = screenRepository;
        _currentUser = currentUser;
        _accessGuard = accessGuard;
        _notifications = notifications;
        _aiService = aiService;
        _logger = logger;
        _uploadRoot = configuration["Storage:UploadPath"] ?? Path.Combine(AppContext.BaseDirectory, "uploads");
    }

    public async Task<ServiceResult<ItemsDto<ProjectScreenDto>>> ListAsync(long projectId, CancellationToken ct = default)
    {
        var auth = await _accessGuard.EnsureAnyProjectPermissionAsync(projectId, ViewScreenPermissions, ct);
        if (!auth.IsSuccess) return ServiceResult<ItemsDto<ProjectScreenDto>>.FromError(auth);

        var items = await _screenRepository.ListByProjectAsync(projectId, ct);
        return ServiceResult<ItemsDto<ProjectScreenDto>>.Ok(new ItemsDto<ProjectScreenDto>(items.Select(MapDto).ToList()));
    }

    public async Task<ServiceResult<ProjectScreenDto>> CreateAsync(long projectId, UpsertProjectScreenForm form, CancellationToken ct = default)
    {
        var auth = await _accessGuard.EnsureProjectPermissionAsync(projectId, PermissionKeys.FigmaCreate, ct);
        if (!auth.IsSuccess) return ServiceResult<ProjectScreenDto>.FromError(auth);

        var validated = await ValidateUpsertAsync(projectId, form, ct);
        if (!validated.IsSuccess) return ServiceResult<ProjectScreenDto>.FromError(validated);
        var (title, kind) = validated.Data;

        string? storedName = null;
        string? fileName = null;
        string? contentType = null;
        if (form.Image != null && form.Image.Length > 0)
        {
            if (form.Image.Length > MaxImageBytes)
                return ServiceResult<ProjectScreenDto>.BadRequest("FILE_TOO_LARGE", "Dung lượng ảnh tối đa là 20 MB.");

            (fileName, storedName, contentType) = await SaveImageAsync(projectId, form.Image, ct);
        }

        var userId = _currentUser.UserIdOrNull!.Value;
        var now = DateTime.UtcNow;
        var entity = new ProjectScreen
        {
            ProjectId = projectId,
            Title = title,
            Kind = kind,
            FigmaUrl = string.IsNullOrWhiteSpace(form.FigmaUrl) ? null : form.FigmaUrl.Trim(),
            DocumentId = form.DocumentId,
            ReqUidsJson = form.DocumentId.HasValue ? NormalizeReqUidsJson(form.ReqUidsJson) : null,
            Notes = string.IsNullOrWhiteSpace(form.Notes) ? null : form.Notes.Trim(),
            ImageFileName = fileName,
            ImageStoredName = storedName,
            ImageContentType = contentType,
            CreatedById = userId,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _screenRepository.AddAsync(entity, ct);
        await _screenRepository.SaveChangesAsync(ct);

        await NotifyAffectedTestOwnersAsync(projectId, entity, filterBySelectedReqs: false, ct);

        var loaded = await _screenRepository.GetWithDetailsAsync(entity.Id, ct);
        return ServiceResult<ProjectScreenDto>.Ok(MapDto(loaded));
    }

    public async Task<ServiceResult<ProjectScreenDto>> UpdateAsync(long projectId, long screenId, UpsertProjectScreenForm form, CancellationToken ct = default)
    {
        var auth = await _accessGuard.EnsureProjectPermissionAsync(projectId, PermissionKeys.FigmaUpdate, ct);
        if (!auth.IsSuccess) return ServiceResult<ProjectScreenDto>.FromError(auth);

        var entity = await _screenRepository.GetByIdAsync(projectId, screenId, track: true, ct);
        if (entity == null)
            return ServiceResult<ProjectScreenDto>.NotFound("NOT_FOUND", "Không tìm thấy screen/layout.");

        var validated = await ValidateUpsertAsync(projectId, form, ct);
        if (!validated.IsSuccess) return ServiceResult<ProjectScreenDto>.FromError(validated);
        var (title, kind) = validated.Data;

        if (form.RemoveImage && !string.IsNullOrEmpty(entity.ImageStoredName))
        {
            DeleteImageFile(projectId, entity.ImageStoredName);
            entity.ImageFileName = null;
            entity.ImageStoredName = null;
            entity.ImageContentType = null;
        }

        if (form.Image != null && form.Image.Length > 0)
        {
            if (form.Image.Length > MaxImageBytes)
                return ServiceResult<ProjectScreenDto>.BadRequest("FILE_TOO_LARGE", "Dung lượng ảnh tối đa là 20 MB.");

            if (!string.IsNullOrEmpty(entity.ImageStoredName))
                DeleteImageFile(projectId, entity.ImageStoredName);

            var (fileName, storedName, contentType) = await SaveImageAsync(projectId, form.Image, ct);
            entity.ImageFileName = fileName;
            entity.ImageStoredName = storedName;
            entity.ImageContentType = contentType;
        }

        entity.Title = title;
        entity.Kind = kind;
        entity.FigmaUrl = string.IsNullOrWhiteSpace(form.FigmaUrl) ? null : form.FigmaUrl.Trim();
        entity.DocumentId = form.DocumentId;
        entity.ReqUidsJson = form.DocumentId.HasValue ? NormalizeReqUidsJson(form.ReqUidsJson) : null;
        entity.Notes = string.IsNullOrWhiteSpace(form.Notes) ? null : form.Notes.Trim();

        await _screenRepository.SaveChangesAsync(ct);

        await NotifyAffectedTestOwnersAsync(projectId, entity, filterBySelectedReqs: true, ct);

        var loaded = await _screenRepository.GetWithDetailsAsync(entity.Id, ct);
        return ServiceResult<ProjectScreenDto>.Ok(MapDto(loaded));
    }

    public async Task<ServiceResult<(Stream Stream, string ContentType)>> GetImageAsync(long projectId, long screenId, CancellationToken ct = default)
    {
        var auth = await _accessGuard.EnsureAnyProjectPermissionAsync(projectId, ViewScreenPermissions, ct);
        if (!auth.IsSuccess) return ServiceResult<(Stream Stream, string ContentType)>.FromError(auth);

        var entity = await _screenRepository.GetByIdAsync(projectId, screenId, track: false, ct);
        if (entity == null || string.IsNullOrEmpty(entity.ImageStoredName))
            return ServiceResult<(Stream Stream, string ContentType)>.NotFound("NOT_FOUND", "Không tìm thấy ảnh.");

        var fullPath = Path.Combine(_uploadRoot, "screens", projectId.ToString(CultureInfo.InvariantCulture), entity.ImageStoredName);
        if (!File.Exists(fullPath))
            return ServiceResult<(Stream Stream, string ContentType)>.NotFound("NOT_FOUND", "Không tìm thấy file ảnh.");

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return ServiceResult<(Stream Stream, string ContentType)>.Ok((stream, entity.ImageContentType ?? "image/png"));
    }

    public async Task<ServiceResult> DeleteAsync(long projectId, long screenId, CancellationToken ct = default)
    {
        var auth = await _accessGuard.EnsureProjectPermissionAsync(projectId, PermissionKeys.FigmaArchive, ct);
        if (!auth.IsSuccess) return auth;

        var entity = await _screenRepository.GetByIdAsync(projectId, screenId, track: true, ct);
        if (entity == null)
            return ServiceResult.NotFound("NOT_FOUND", "Không tìm thấy screen/layout.");

        var storedName = entity.ImageStoredName;
        _screenRepository.Remove(entity);
        await _screenRepository.SaveChangesAsync(ct);

        if (!string.IsNullOrEmpty(storedName))
            DeleteImageFile(projectId, storedName);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult<GenerateLayoutResponseDto>> GenerateLayoutAsync(long projectId, GenerateLayoutRequestDto request, CancellationToken ct = default)
    {
        var auth = await _accessGuard.EnsureProjectPermissionAsync(projectId, PermissionKeys.FigmaCreate, ct);
        if (!auth.IsSuccess) return ServiceResult<GenerateLayoutResponseDto>.FromError(auth);

        var aiAuth = await _accessGuard.EnsureProjectPermissionAsync(projectId, PermissionKeys.AiUse, ct);
        if (!aiAuth.IsSuccess) return ServiceResult<GenerateLayoutResponseDto>.FromError(aiAuth);

        var requestedDocIds = new List<long>();
        if (request.DocumentId > 0) requestedDocIds.Add(request.DocumentId);
        if (request.DocumentIds != null) requestedDocIds.AddRange(request.DocumentIds.Where(id => id > 0));
        requestedDocIds.AddRange(ParseDocIds(request.DocumentIdsJson));
        var docIds = requestedDocIds.Distinct().ToList();

        if (docIds.Count == 0)
            return ServiceResult<GenerateLayoutResponseDto>.BadRequest("VALIDATION_ERROR", "Vui lòng chọn ít nhất một tài liệu.");

        var docs = await _screenRepository.ListDocumentsByIdsAsync(projectId, docIds, ct);
        if (docs.Count == 0)
            return ServiceResult<GenerateLayoutResponseDto>.NotFound("DOCUMENT_NOT_FOUND", "Không tìm thấy tài liệu trong dự án này.");

        // Giữ thứ tự tài liệu theo lựa chọn của người dùng
        docs = docIds
            .Select(id => docs.FirstOrDefault(d => d.Id == id))
            .Where(d => d != null)
            .Cast<DocumentNode>()
            .ToList();

        var versionIds = docs
            .Select(d => d.BaselineVersionId ?? d.CurrentVersionId)
            .Where(v => v.HasValue)
            .Select(v => v!.Value)
            .Distinct()
            .ToList();

        var allReqs = versionIds.Count > 0
            ? await _screenRepository.ListRequirementsByVersionIdsAsync(versionIds, ct)
            : new List<RequirementItem>();

        var selectedUids = (request.ReqUids ?? new List<string>())
            .Concat(ParseReqUids(request.ReqUidsJson))
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Select(u => u.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var pairedReqs = new List<(DocumentNode Doc, RequirementItem Req)>();
        foreach (var d in docs)
        {
            var vid = d.BaselineVersionId ?? d.CurrentVersionId;
            if (!vid.HasValue) continue;
            var docReqs = allReqs.Where(r => r.VersionId == vid.Value);
            if (selectedUids.Count > 0)
                docReqs = docReqs.Where(r => selectedUids.Contains(r.ReqUid, StringComparer.OrdinalIgnoreCase));
            foreach (var r in docReqs)
                pairedReqs.Add((d, r));
        }

        byte[]? refImageBytes = null;
        string? refImageMime = null;
        if (request.ReferenceImage != null && request.ReferenceImage.Length > 0)
        {
            if (request.ReferenceImage.Length > MaxImageBytes)
                return ServiceResult<GenerateLayoutResponseDto>.BadRequest("IMAGE_TOO_LARGE", "Ảnh tham khảo tối đa 20 MB.");

            using var ms = new MemoryStream();
            await request.ReferenceImage.CopyToAsync(ms, ct);
            refImageBytes = ms.ToArray();
            refImageMime = string.IsNullOrWhiteSpace(request.ReferenceImage.ContentType) ? "image/png" : request.ReferenceImage.ContentType;
        }

        var hasRefImage = refImageBytes != null && refImageBytes.Length > 0;
        var isFlow = request.GenerateFlow == true || docs.Count > 1;
        var maxScreens = Math.Clamp(request.MaxScreens ?? 4, 2, 6);
        var userId = _currentUser.UserIdOrNull!.Value;
        var now = DateTime.UtcNow;
        var dir = Path.Combine(_uploadRoot, "screens", projectId.ToString(CultureInfo.InvariantCulture));
        Directory.CreateDirectory(dir);

        if (isFlow)
        {
            var prompt = LayoutSvgGenerator.BuildFlowPrompt(docs, pairedReqs, request.Title, request.Notes, hasRefImage, maxScreens);
            List<LayoutSvgGenerator.FlowScreenBlueprint>? flowBps = null;
            var usedAi = false;
            try
            {
                var raw = hasRefImage
                    ? await _aiService.GenerateTextWithImageAsync(prompt, refImageBytes, refImageMime, ct)
                    : await _aiService.GenerateTextAsync(prompt, ct);
                flowBps = LayoutSvgGenerator.TryParseFlowBlueprints(raw, maxScreens);
                if (flowBps != null && flowBps.Count > 0) usedAi = true;
                else _logger.LogWarning("AI returned unparseable flow layout JSON for project {ProjectId}. Raw length: {Len}", projectId, raw?.Length ?? 0);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AI flow layout generation failed for project {ProjectId}, using structured fallback.", projectId);
            }

            flowBps ??= LayoutSvgGenerator.BuildFlowFallbackBlueprints(docs, pairedReqs, request.Title, request.Notes, maxScreens);

            var primaryDoc = docs[0];
            var createdEntities = new List<(ProjectScreen Entity, string Svg, int StepOrder, string? WorkflowStep)>();

            for (var idx = 0; idx < flowBps.Count; idx++)
            {
                var stepBp = flowBps[idx];
                var stepOrder = stepBp.StepOrder > 0 ? stepBp.StepOrder : idx + 1;
                var rawTitle = string.IsNullOrWhiteSpace(stepBp.ScreenTitle)
                    ? $"{primaryDoc.Title} · Step {stepOrder}"
                    : stepBp.ScreenTitle.Trim();
                var screenTitle = $"{stepOrder}. {rawTitle}";
                if (screenTitle.Length > 200) screenTitle = screenTitle[..200];

                var svg = LayoutSvgGenerator.RenderSvg(stepBp.ToUiBlueprint());
                var (originalFileName, storedName) = await SaveSvgFileAsync(dir, screenTitle, $"layout_{stepOrder}", svg, ct);

                var stepReqUids = stepBp.ReqUids
                    .Where(u => !string.IsNullOrWhiteSpace(u))
                    .Select(u => u.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                var matchedPair = stepReqUids.Count > 0
                    ? pairedReqs.FirstOrDefault(p => stepReqUids.Contains(p.Req.ReqUid, StringComparer.OrdinalIgnoreCase))
                    : default;
                var linkedDocId = matchedPair.Doc?.Id ?? primaryDoc.Id;
                var notePrefix = string.IsNullOrWhiteSpace(stepBp.WorkflowStep) ? $"Step {stepOrder}" : stepBp.WorkflowStep.Trim();
                var combinedNotes = string.IsNullOrWhiteSpace(request.Notes)
                    ? $"{notePrefix} · {(usedAi ? "AI workflow layout (SVG)" : "Auto-generated workflow layout (SVG)")}"
                    : $"{notePrefix} · {request.Notes.Trim()}";

                var entity = new ProjectScreen
                {
                    ProjectId = projectId,
                    Title = screenTitle,
                    Kind = "LAYOUT",
                    DocumentId = linkedDocId,
                    ReqUidsJson = stepReqUids.Count > 0 ? JsonSerializer.Serialize(stepReqUids) : (selectedUids.Count > 0 ? JsonSerializer.Serialize(selectedUids) : null),
                    Notes = combinedNotes,
                    ImageFileName = originalFileName,
                    ImageStoredName = storedName,
                    ImageContentType = "image/svg+xml",
                    CreatedById = userId,
                    CreatedAt = now,
                    UpdatedAt = now
                };

                await _screenRepository.AddAsync(entity, ct);
                createdEntities.Add((entity, svg, stepOrder, stepBp.WorkflowStep));
            }

            await _screenRepository.SaveChangesAsync(ct);

            var ids = createdEntities.Select(x => x.Entity.Id).ToList();
            var loadedList = await _screenRepository.ListWithDetailsByIdsAsync(ids, ct);

            var itemsDto = createdEntities.Select(x =>
            {
                var loaded = loadedList.First(s => s.Id == x.Entity.Id);
                return new GenerateLayoutItemDto
                {
                    Screen = MapDto(loaded),
                    SvgContent = x.Svg,
                    UsedAi = usedAi,
                    StepOrder = x.StepOrder,
                    WorkflowStep = x.WorkflowStep
                };
            }).ToList();

            var first = itemsDto[0];
            return ServiceResult<GenerateLayoutResponseDto>.Ok(new GenerateLayoutResponseDto
            {
                Screen = first.Screen,
                SvgContent = first.SvgContent,
                UsedAi = usedAi,
                Items = itemsDto
            });
        }

        // Single-screen generation (backward compatible)
        var doc = docs[0];
        var targetReqs = pairedReqs.Select(p => p.Req).ToList();
        var layoutTitle = !string.IsNullOrWhiteSpace(request.Title)
            ? request.Title.Trim()
            : $"{doc.Title} · Layout";
        if (layoutTitle.Length > 200) layoutTitle = layoutTitle[..200];

        var singlePrompt = LayoutSvgGenerator.BuildPrompt(layoutTitle, doc, targetReqs, request.Notes, hasRefImage);
        LayoutSvgGenerator.UiBlueprint? blueprint = null;
        var singleUsedAi = false;
        try
        {
            var raw = hasRefImage
                ? await _aiService.GenerateTextWithImageAsync(singlePrompt, refImageBytes, refImageMime, ct)
                : await _aiService.GenerateTextAsync(singlePrompt, ct);
            blueprint = LayoutSvgGenerator.TryParseBlueprint(raw);
            if (blueprint != null) singleUsedAi = true;
            else _logger.LogWarning("AI returned unparseable layout JSON for document {DocumentId}. Raw length: {Len}", doc.Id, raw?.Length ?? 0);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI layout generation failed for document {DocumentId}, using structured fallback.", doc.Id);
        }

        blueprint ??= LayoutSvgGenerator.BuildFallbackBlueprint(layoutTitle, doc, targetReqs, request.Notes);
        var singleSvg = LayoutSvgGenerator.RenderSvg(blueprint);
        var (singleFileName, singleStoredName) = await SaveSvgFileAsync(dir, layoutTitle, "layout", singleSvg, ct);

        var singleEntity = new ProjectScreen
        {
            ProjectId = projectId,
            Title = layoutTitle,
            Kind = "LAYOUT",
            DocumentId = doc.Id,
            ReqUidsJson = selectedUids.Count > 0 ? JsonSerializer.Serialize(selectedUids) : null,
            Notes = string.IsNullOrWhiteSpace(request.Notes)
                ? (singleUsedAi ? "AI generated wireframe (SVG)" : "Auto-generated wireframe (SVG)")
                : request.Notes.Trim(),
            ImageFileName = singleFileName,
            ImageStoredName = singleStoredName,
            ImageContentType = "image/svg+xml",
            CreatedById = userId,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _screenRepository.AddAsync(singleEntity, ct);
        await _screenRepository.SaveChangesAsync(ct);

        var singleLoaded = await _screenRepository.GetWithDetailsAsync(singleEntity.Id, ct);
        var singleDto = MapDto(singleLoaded);
        return ServiceResult<GenerateLayoutResponseDto>.Ok(new GenerateLayoutResponseDto
        {
            Screen = singleDto,
            SvgContent = singleSvg,
            UsedAi = singleUsedAi,
            Items = new List<GenerateLayoutItemDto>
            {
                new()
                {
                    Screen = singleDto,
                    SvgContent = singleSvg,
                    UsedAi = singleUsedAi,
                    StepOrder = 1
                }
            }
        });
    }

    private async Task<ServiceResult<(string Title, string Kind)>> ValidateUpsertAsync(
        long projectId,
        UpsertProjectScreenForm form,
        CancellationToken ct)
    {
        var title = form.Title?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
            return ServiceResult<(string, string)>.BadRequest("VALIDATION_ERROR", "Tên screen/layout phải từ 1 đến 200 ký tự.");

        var kind = (form.Kind ?? "SCREEN").Trim().ToUpperInvariant();
        if (kind != "SCREEN" && kind != "LAYOUT")
            return ServiceResult<(string, string)>.BadRequest("VALIDATION_ERROR", "Loại chỉ có thể là SCREEN hoặc LAYOUT.");

        if (!string.IsNullOrWhiteSpace(form.FigmaUrl))
        {
            if (!Uri.TryCreate(form.FigmaUrl.Trim(), UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
                !(uri.Host.Equals("figma.com", StringComparison.OrdinalIgnoreCase) ||
                  uri.Host.EndsWith(".figma.com", StringComparison.OrdinalIgnoreCase)))
            {
                return ServiceResult<(string, string)>.BadRequest(
                    "INVALID_FIGMA_URL",
                    "Link Figma phải là URL hợp lệ thuộc tên miền figma.com.");
            }
        }

        if (form.DocumentId.HasValue)
        {
            var docExists = await _screenRepository.DocumentExistsInProjectAsync(projectId, form.DocumentId.Value, ct);
            if (!docExists)
                return ServiceResult<(string, string)>.BadRequest("DOCUMENT_NOT_FOUND", "Không tìm thấy tài liệu trong dự án này.");
        }

        return ServiceResult<(string, string)>.Ok((title, kind));
    }

    private async Task NotifyAffectedTestOwnersAsync(
        long projectId,
        ProjectScreen entity,
        bool filterBySelectedReqs,
        CancellationToken ct)
    {
        if (!entity.DocumentId.HasValue) return;

        var filterReqUids = filterBySelectedReqs ? ParseReqUids(entity.ReqUidsJson) : null;
        var affectedCaseInfo = await _screenRepository.ListAffectedActiveTestCasesAsync(
            projectId, entity.DocumentId.Value, filterReqUids, ct);
        if (affectedCaseInfo.Count == 0) return;

        var actorId = _currentUser.UserIdOrNull ?? 0;
        var moduleIds = affectedCaseInfo.Select(x => x.ModuleId).Distinct().ToList();
        var targetUserIds = await _screenRepository.ListModuleAssigneeIdsAsync(moduleIds, ct);
        if (targetUserIds.Count == 0)
            targetUserIds = await _screenRepository.ListActiveProjectMemberIdsAsync(projectId, ct);

        var sampleCodes = string.Join(", ", affectedCaseInfo.Select(x => x.Code).Take(3));
        var msg = $"Màn hình/Layout \"{entity.Title}\" vừa cập nhật, có thể ảnh hưởng {affectedCaseInfo.Count} test case ({sampleCodes}).";
        foreach (var uid in targetUserIds)
        {
            if (uid == actorId) continue;
            await _notifications.NotifyAsync(
                uid,
                "TESTCASE_DESIGN_CHANGED",
                $"Cảnh báo UI/UX cập nhật: {entity.Title}",
                msg,
                $"/projects/{projectId}/tests",
                ct);
        }
    }

    private static async Task<(string FileName, string StoredName)> SaveSvgFileAsync(
        string dir,
        string title,
        string fallbackSlug,
        string svg,
        CancellationToken ct)
    {
        var safeSlug = string.Concat(title.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_')).Trim('_');
        if (string.IsNullOrWhiteSpace(safeSlug)) safeSlug = fallbackSlug;
        if (safeSlug.Length > 60) safeSlug = safeSlug[..60];
        var originalFileName = $"{safeSlug}.svg";
        var storedName = $"{Guid.NewGuid():N}_{originalFileName}";
        await File.WriteAllTextAsync(Path.Combine(dir, storedName), svg, Encoding.UTF8, ct);
        return (originalFileName, storedName);
    }

    private async Task<(string FileName, string StoredName, string ContentType)> SaveImageAsync(long projectId, IFormFile file, CancellationToken ct)
    {
        var originalName = Path.GetFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(originalName)) originalName = "screen.png";
        if (originalName.Length > 200) originalName = originalName[^200..];

        var safeStoredName = $"{Guid.NewGuid():N}_{string.Concat(originalName.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch))}";
        var dir = Path.Combine(_uploadRoot, "screens", projectId.ToString(CultureInfo.InvariantCulture));
        Directory.CreateDirectory(dir);
        var fullPath = Path.Combine(dir, safeStoredName);

        await using var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(stream, ct);

        var ctType = string.IsNullOrWhiteSpace(file.ContentType) ? "image/png" : file.ContentType;
        return (originalName, safeStoredName, ctType);
    }

    private void DeleteImageFile(long projectId, string storedName)
    {
        var fullPath = Path.Combine(_uploadRoot, "screens", projectId.ToString(CultureInfo.InvariantCulture), storedName);
        if (File.Exists(fullPath))
        {
            try { File.Delete(fullPath); } catch { /* ignore */ }
        }
    }

    private static ProjectScreenDto MapDto(ProjectScreen s) => new()
    {
        ScreenId = s.Id,
        ProjectId = s.ProjectId,
        Title = s.Title,
        Kind = s.Kind,
        FigmaUrl = s.FigmaUrl,
        HasImage = !string.IsNullOrEmpty(s.ImageStoredName),
        ImageFileName = s.ImageFileName,
        DocumentId = s.DocumentId,
        DocumentTitle = s.Document?.Title,
        ReqUids = ParseReqUids(s.ReqUidsJson),
        Notes = s.Notes,
        CreatedBy = ServiceMappingExtensions.MapUserRef(s.CreatedBy),
        CreatedAt = s.CreatedAt.ToString("O", CultureInfo.InvariantCulture),
        UpdatedAt = s.UpdatedAt.ToString("O", CultureInfo.InvariantCulture)
    };

    private static string? NormalizeReqUidsJson(string? raw)
    {
        var list = ParseReqUids(raw);
        return list.Count == 0 ? null : JsonSerializer.Serialize(list);
    }

    private static List<long> ParseDocIds(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return new List<long>();
        try
        {
            return (JsonSerializer.Deserialize<List<long>>(raw) ?? new List<long>())
                .Where(id => id > 0)
                .Distinct()
                .ToList();
        }
        catch
        {
            return new List<long>();
        }
    }

    private static List<string> ParseReqUids(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return new List<string>();
        try
        {
            var items = JsonSerializer.Deserialize<List<string>>(raw);
            return items?
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList() ?? new List<string>();
        }
        catch
        {
            return new List<string>();
        }
    }
}
