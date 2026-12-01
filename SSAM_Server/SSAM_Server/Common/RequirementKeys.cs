namespace SSAM_Server.Common;

public static class RequirementKeys
{
    /// <summary>
    /// "REQ-xxx" ngắn (&lt;= 8 ký tự) thì giữ, ngược lại REQ-{(index &gt;= 0 ? index + 1 : sortOrder + 1):D2}.
    /// </summary>
    public static string Display(string reqUid, int sortOrder, int index = -1) =>
        reqUid.StartsWith("REQ-", StringComparison.OrdinalIgnoreCase) && reqUid.Length <= 8
            ? reqUid.ToUpperInvariant()
            : $"REQ-{(index >= 0 ? index + 1 : sortOrder + 1):D2}";
}
