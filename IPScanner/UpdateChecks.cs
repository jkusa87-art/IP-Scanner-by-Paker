using System.Text.RegularExpressions;

namespace PakerIPScanner;

internal static class UpdateChecks
{
    public const long MaxInstallerBytes = 512L * 1024 * 1024;
#if WIN7
    public const string Setup = "IPScanner-Windows7.exe";
#else
    public const string Setup = "IPScanner-Windows.exe";
#endif
    public static bool TryVersion(string text, out Version version)
    {
        version = new Version(0, 0, 0);
        if (!Regex.IsMatch(text, @"^v?[0-9]{1,6}\.[0-9]{1,6}\.[0-9]{1,6}$") || !Version.TryParse(text.TrimStart('v'), out var v)) return false;
        version = v; return true;
    }
    public static bool RepoValid(string repo) => Regex.IsMatch(repo, @"^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$") && !repo.Split('/').Any(s => s is "." or "..");
    public static bool SafeAsset(string repo, string tag, string name, string url, long size, string? digest) =>
        RepoValid(repo) && TryVersion(tag, out var v) && tag == "v" + v.ToString(3) &&
        (name == Setup
#if !WIN7
        || name == $"PakerIPScanner-Setup-{v.ToString(3)}.exe"
#endif
        ) &&
        url == $"https://github.com/{repo}/releases/download/{tag}/{name}" && size is > 0 and <= MaxInstallerBytes &&
        digest != null && Regex.IsMatch(digest, @"\A[0-9a-fA-F]{64}\z");
    public static bool SafeRedirect(Uri u) => u.Scheme == "https" && u.IsDefaultPort && u.UserInfo.Length == 0 &&
        u.Host is "release-assets.githubusercontent.com" or "objects.githubusercontent.com" or "github-releases.githubusercontent.com";
}
