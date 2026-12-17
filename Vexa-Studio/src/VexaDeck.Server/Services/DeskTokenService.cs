using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

namespace VexaDeck.Server.Services;

/// <summary>
/// Desktop token for VexaDesk and <c>vexa notify</c>. The secret is random
/// (256 bits), stored with DPAPI and the file ACL is limited to the current
/// user. It never lives in config.json.
/// </summary>
internal sealed class DeskTokenService
{
    private readonly string _path;
    private readonly string _statePath;
    private readonly string _dataDir;
    private string? _cached;

    public DeskTokenService(string dataDir)
    {
        _dataDir = dataDir;
        _path = Path.Combine(dataDir, "desk.token");
        _statePath = Path.Combine(dataDir, "desk-state.json");
    }

    public string DataDir => _dataDir;

    public string EnsureToken()
    {
        if (_cached is not null) return _cached;
        if (File.Exists(_path))
        {
            var protectedValue = File.ReadAllText(_path).Trim();
            var plain = Dpapi.Unprotect(protectedValue);
            if (!string.IsNullOrWhiteSpace(plain))
            {
                HardenAcl(_path);
                _cached = plain;
                return plain;
            }
        }
        return Rotate();
    }

    public string Rotate()
    {
        var token = V2.RandomB64(32);
        var protectedValue = Dpapi.Protect(token);
        if (protectedValue is null)
            throw new InvalidOperationException("DPAPI no pudo proteger el token de escritorio.");
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, protectedValue);
        HardenAcl(tmp);
        File.Move(tmp, _path, true);
        _cached = token;
        return token;
    }

    public bool Verify(string? candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate)) return false;
        var expected = Encoding.UTF8.GetBytes(EnsureToken());
        var actual = Encoding.UTF8.GetBytes(candidate.Trim());
        return expected.Length == actual.Length && CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    /// <summary>Token for the CLI. Returns null when the token file does not exist yet.</summary>
    public string? TryReadToken()
    {
        if (!File.Exists(_path)) return null;
        try { return Dpapi.Unprotect(File.ReadAllText(_path).Trim()); }
        catch { return null; }
    }

    public void RecordConnection()
    {
        try
        {
            File.WriteAllText(_statePath, JsonSerializer.Serialize(new { lastConnectedAt = DateTimeOffset.UtcNow }));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public DateTimeOffset? LastConnectedAt
    {
        get
        {
            try
            {
                if (!File.Exists(_statePath)) return null;
                using var doc = JsonDocument.Parse(File.ReadAllText(_statePath));
                if (doc.RootElement.TryGetProperty("lastConnectedAt", out var value) && value.TryGetDateTimeOffset(out var parsed))
                    return parsed;
            }
            catch { }
            return null;
        }
    }

    private static void HardenAcl(string path)
    {
        try
        {
            if (!OperatingSystem.IsWindows()) return;
            var user = WindowsIdentity.GetCurrent().User;
            if (user is null) return;
            var security = new FileSecurity();
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl, AccessControlType.Allow));
            new FileInfo(path).SetAccessControl(security);
        }
        catch { }
    }
}
