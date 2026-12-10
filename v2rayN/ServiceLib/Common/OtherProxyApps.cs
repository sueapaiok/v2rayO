namespace ServiceLib.Common;

/// <summary>
/// Another v2rayN / Clash / bare core running next to this one. Two of them with TUN on fight over
/// the system route (same 172.18.0.1 address), so traffic half works and the delay test fails.
/// That was the cause of the earlier "connects but can't reach anything" reports.
/// </summary>
public static class OtherProxyApps
{
    public sealed record Item(int Pid, string Name, string? Path);

    private static readonly string[] _guiNames = ["v2rayN", "v2rayO", "Clash for Windows", "clash-verge", "Clash Verge", "clash-nyanpasu"];
    private static readonly string[] _coreNames = ["xray", "sing-box", "mihomo", "verge-mihomo", "clash", "clash-meta"];

    public static List<Item> Find()
    {
        var list = new List<Item>();
        if (!Utils.IsWindows())
        {
            return list;
        }
        var ownDir = AppContext.BaseDirectory.TrimEnd('\\', '/');
        var ownPid = Environment.ProcessId;
        foreach (var name in _guiNames.Concat(_coreNames))
        {
            Process[] procs;
            try
            {
                procs = Process.GetProcessesByName(name);
            }
            catch
            {
                continue;
            }
            foreach (var p in procs)
            {
                using (p)
                {
                    if (p.Id == ownPid)
                    {
                        continue;
                    }
                    string? path = null;
                    try
                    {
                        path = p.MainModule?.FileName;
                    }
                    catch
                    {
                        // Elevated process seen from a normal one: path hidden, still a conflict.
                    }
                    if (path != null && path.StartsWith(ownDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    list.Add(new Item(p.Id, name, path));
                }
            }
        }
        return list;
    }

    /// <summary>Short Chinese description, one line per program; cores started by a listed GUI are folded in.</summary>
    public static string Describe(List<Item> items)
    {
        var guis = items.Where(t => _guiNames.Contains(t.Name)).ToList();
        var lines = guis.Select(t => $"• {t.Name}" + (t.Path.IsNullOrEmpty() ? "（以管理员身份运行）" : $"（{Path.GetDirectoryName(t.Path)}）")).ToList();
        if (guis.Count == 0)
        {
            lines.AddRange(items.Select(t => $"• {t.Name}" + (t.Path.IsNullOrEmpty() ? "" : $"（{Path.GetDirectoryName(t.Path)}）")).Distinct());
        }
        return string.Join("\n", lines);
    }

    /// <summary>Closes them (with their cores). Elevated ones need an elevated taskkill, which shows a UAC prompt.</summary>
    public static async Task<bool> CloseAsync(List<Item> items)
    {
        var failed = new List<Item>();
        foreach (var it in items)
        {
            try
            {
                using var p = Process.GetProcessById(it.Pid);
                p.Kill(entireProcessTree: true);
                await p.WaitForExitAsync(new CancellationTokenSource(3000).Token);
            }
            catch (ArgumentException)
            {
                // Already gone (e.g. a core closed together with its GUI).
            }
            catch
            {
                failed.Add(it);
            }
        }
        if (failed.Count == 0)
        {
            return true;
        }
        if (Utils.IsAdministrator())
        {
            return false;
        }
        try
        {
            var args = "/F /T " + string.Join(" ", failed.Select(t => $"/PID {t.Pid}"));
            using var proc = Process.Start(new ProcessStartInfo("taskkill", args)
            {
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden,
            });
            if (proc != null)
            {
                await proc.WaitForExitAsync(new CancellationTokenSource(10000).Token);
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog("OtherProxyApps", ex);
            return false;
        }
        return failed.All(t =>
        {
            try
            {
                using var p = Process.GetProcessById(t.Pid);
                return p.HasExited;
            }
            catch
            {
                return true;
            }
        });
    }
}
