namespace BrfOnline.Routing;

/// <summary>
/// Registri terpusat seluruh route View (UI) dan Endpoint MVC Controller (API).
/// </summary>
public static class AppRoutes
{
    // View Routes (UI)
    public const string Home = "/";
    public const string Dashboard = "/dashboard";
    public const string Login = "/login";
    public const string ForgotPassword = "/forgot-password";
    public const string VerifyOtp = "/verify-otp";
    public const string BrfList = "/brf";
    public const string BrfCreate = "/brf/new";
    public const string BrfDetail = "/brf/{Id:guid}";
    public const string BrfEdit = "/brf/{Id:guid}/edit";
    public const string Ranking = "/ranking";
    public const string AdminCriteria = "/admin/criteria";
    public const string Announcements = "/announcements";
    public const string MasterData = "/masterdata";
    public const string MasterDataUsers = "/masterdata/users";
    public const string MasterDataDepartments = "/masterdata/departments";
    public const string MasterDataRoles = "/masterdata/roles";
    public const string MasterDataTimelines = "/masterdata/timelines";
    public const string MasterDataIbcdQuestions = "/masterdata/ibcd-questions";

    public const string Forbidden = "/403";
    public const string NotFound = "/not-found";

    // Helper pembentuk URL dinamis
    public static string BrfDetailUrl(Guid id) => $"/brf/{id}";
    public static string BrfEditUrl(Guid id) => $"/brf/{id}/edit";
    public static string LoginUrl(string? returnUrl = null)
        => IsSafeLocalReturnUrl(returnUrl)
            ? $"{Login}?returnUrl={Uri.EscapeDataString(returnUrl!)}"
            : Login;

    public static string VerifyOtpUrl(string email, string flow = "reset", string? returnUrl = null)
    {
        var url = $"/verify-otp?email={Uri.EscapeDataString(email)}&flow={Uri.EscapeDataString(flow)}";
        if (IsSafeLocalReturnUrl(returnUrl))
        {
            url += $"&returnUrl={Uri.EscapeDataString(returnUrl!)}";
        }
        return url;
    }

    public static bool IsSafeLocalReturnUrl(string? returnUrl)
        => !string.IsNullOrWhiteSpace(returnUrl)
           && returnUrl.StartsWith('/')
           && !returnUrl.StartsWith("//", StringComparison.Ordinal)
           && !returnUrl.StartsWith("/\\", StringComparison.Ordinal)
           && !returnUrl.Equals(Login, StringComparison.OrdinalIgnoreCase);

    public static string BrfPdfApiUrl(Guid id) => $"/api/brf/{id}/pdf";

    // MVC API Controller Routes
    public const string ApiAuth = "api/auth";
    public const string ApiBrf = "api/brf";
    public const string ApiScoring = "api/brf/{brfId:guid}/score";
    public const string ApiCriteria = "api/criteria";
    public const string ApiRanking = "api/ranking";
    public const string ApiLookups = "api/lookups";
    public const string ApiMasterData = "api/masterdata";
    public const string ApiRatePriorities = "api/rate-priorities";
    public const string ApiAnnouncements = "api/announcements";
    public const string ApiIbcd = "api/ibcd";
}
