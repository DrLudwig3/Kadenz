// Toolbox tiles for Kadenz. The Toolbox host compiles this folder at runtime: save the file and the
// tiles update, no build needed. Scope name/icon/colour live in toolbox.json next to this file.

using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Kadenz.Toolbox;

[ToolboxGroup("Open", Order = 1, Color = "#4f8cff")]
[ToolboxGroup("Play", Order = 2, Color = "#b87333")]
[ToolboxGroup("Checks", Order = 3, Color = "#3ddc84")]
public static class KadenzScripts
{
    const string ClaudeSession = "Kadenz Unity";
    const int EditorPort = 7777;       // the game's default port, used when the Editor hosts
    const int LocalGamePort = 7778;    // separate, so a local game works while the Editor is hosting

    // ---- Open ----------------------------------------------------------------------------------

    [ToolboxScript("Start dev session", Group = "Open", Icon = "rocket", Kind = ScriptKind.Launch, Order = 1,
        Description = "Unity with the project (if not open yet) plus the Claude session \"Kadenz Unity\"")]
    public static async Task StartDevSession(ScriptContext ctx)
    {
        if (await EditorState(ctx) == null) ctx.Launch(UnityExe(ctx), $"-projectPath \"{ctx.ProjectRoot}\"");
        else ctx.Log("Unity is already open");
        await ctx.LaunchPowerShellAsync(ctx.ProjectRoot, $"claude --resume '{ClaudeSession}'", title: ClaudeSession, background: "#2a2118");
    }

    [ToolboxScript("Project folder", Group = "Open", Icon = "folder", Kind = ScriptKind.Launch, Order = 2)]
    public static void OpenFolder(ScriptContext ctx) => ctx.Launch(ctx.ProjectRoot);

    // ---- Play ----------------------------------------------------------------------------------

    [ToolboxScript("Multiplayer game", Group = "Play", Icon = "gamepad", Kind = ScriptKind.Launch, Order = 1,
        Description = "Starts one host and the other players as clients from the release build, connected to each other, side by side. Uses port 7778, so the Editor can host at the same time.")]
    public static async Task<ScriptResult> MultiplayerGame(ScriptContext ctx, [Param(Label = "Players", Min = 2, Max = 4)] int players = 2)
    {
        if (UdpPortInUse(LocalGamePort)) return ScriptResult.Fail("a local game is already running, close it first");
        if (!await ConfirmIfOutdated(ctx)) return ScriptResult.Fail(NotStarted);

        var screen = WindowPlacement.PrimaryWorkArea();
        // Quarters are close to 16:9; a taller window would cut off the sides of the room.
        await StartPlayer(ctx, $"-kadenz-host -kadenz-port {LocalGamePort}", "host", screen.Cell(2, 2, 0, 0));
        for (var i = 1; i < players; i++)
            await StartPlayer(ctx, $"-kadenz-join 127.0.0.1 -kadenz-port {LocalGamePort}", $"client{i}", screen.Cell(2, 2, i / 2, i % 2));
        return ScriptResult.Ok($"{players} players started");
    }

    [ToolboxScript("Join the Editor", Group = "Play", Icon = "link", Kind = ScriptKind.Launch, Order = 2,
        Description = "Starts one client from the release build that joins the game hosted in the Editor (press Play and Host there first)")]
    public static async Task<ScriptResult> JoinEditor(ScriptContext ctx)
    {
        if (!UdpPortInUse(EditorPort)) return ScriptResult.Fail("nobody is hosting: press Play, then Host in the Editor");
        if (!await ConfirmIfOutdated(ctx)) return ScriptResult.Fail(NotStarted);
        await StartPlayer(ctx, $"-kadenz-join 127.0.0.1 -kadenz-port {EditorPort}", "editor-client", WindowPlacement.PrimaryWorkArea().Cell(2, 2, 0, 1));
        return ScriptResult.Ok("client started");
    }

    // ---- Checks --------------------------------------------------------------------------------

    [ToolboxScript("EditMode tests", Group = "Checks", Icon = "check-circle", Badge = BadgeMode.Always, Order = 1,
        Description = "Game rule tests, run in the open Editor (a second or two)")]
    public static Task<ScriptResult> EditModeTests(ScriptContext ctx) => RunTests(ctx, "editor", "Kadenz.Tests.EditMode");

    [ToolboxScript("PlayMode tests", Group = "Checks", Icon = "flask", Badge = BadgeMode.Always, Order = 2,
        Description = "Network tests with a host and two clients, run in the open Editor (about 20 seconds; enters Play mode)")]
    public static Task<ScriptResult> PlayModeTests(ScriptContext ctx) => RunTests(ctx, "playmode", "Kadenz.Tests.PlayMode");

    [ToolboxScript("Git status", Group = "Checks", Icon = "git-branch", Order = 3,
        Description = "Branch, changed files and commits not pushed yet (as of the last fetch)")]
    public static async Task<ScriptResult> GitStatus(ScriptContext ctx)
    {
        var (code, output) = await ctx.CaptureProcessAsync("git", "status --short --branch");
        if (code != 0) return ScriptResult.Fail("git failed, see log", code);
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var branch = lines[0].TrimStart('#', ' ').Split("...")[0];
        var ahead = Regex.Match(lines[0], @"ahead (\d+)");
        return ScriptResult.Ok($"{branch}: {lines.Length - 1} changed, {(ahead.Success ? ahead.Groups[1].Value : "0")} to push");
    }

    // ---- Helpers -------------------------------------------------------------------------------

    /// <summary>The bridge CLI by full path: the host's PATH may not contain it.</summary>
    static string UnityCli() => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Unity", "bin", "unity.exe");

    static string UnityExe(ScriptContext ctx)
    {
        var version = Regex.Match(File.ReadAllText(ctx.ProjectPath("ProjectSettings", "ProjectVersion.txt")), @"m_EditorVersion:\s*(\S+)").Groups[1].Value;
        var editors = ctx.Config.Tools.GetValueOrDefault("unityEditors") ?? @"C:\Program Files\Unity\Hub\Editor";
        var exe = Path.Combine(editors, version, "Editor", "Unity.exe");
        return File.Exists(exe) ? exe : throw new ToolboxException($"Unity {version} not installed at {exe}");
    }

    static Task<ProcessOutput> Bridge(ScriptContext ctx, string command)
        => ctx.CaptureAsync(UnityCli(), $"command {command} --project-path \"{ctx.ProjectRoot}\" --json --non-interactive --no-banner");

    /// <summary>"ready", "starting", ... for this project's Editor, or null when it is not open.</summary>
    static async Task<string?> EditorState(ScriptContext ctx)
    {
        var output = await ctx.CaptureAsync(UnityCli(), "status --format tsv --no-header --non-interactive --no-banner");
        return output.Stdout.Split('\n').Select(line => line.Trim().Split('\t'))
            .Where(c => c.Length >= 3 && string.Equals(c[2].Replace('/', '\\').TrimEnd('\\'), ctx.ProjectRoot.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            .Select(c => c[1]).FirstOrDefault();
    }

    /// <summary>Tests must not interrupt somebody playing in the Editor.</summary>
    static async Task RequireIdleEditor(ScriptContext ctx)
    {
        var state = await EditorState(ctx);
        if (state == null) throw new ToolboxException("the project is not open in Unity");
        if (state != "ready") throw new ToolboxException($"Unity is {state}, try again in a moment");
        var status = await Bridge(ctx, "editor status");
        using var json = ParseLast(status.Stdout) ?? throw new ToolboxException("no answer from Unity, see log");
        if (json.RootElement.GetProperty("playMode").GetString() != "stopped") throw new ToolboxException("Unity is in Play mode, stop it first");
        if (json.RootElement.GetProperty("compiling").GetBoolean()) throw new ToolboxException("Unity is compiling, try again in a moment");
    }

    static async Task<ScriptResult> RunTests(ScriptContext ctx, string mode, string assembly)
    {
        await RequireIdleEditor(ctx);
        ctx.Status("running");
        var start = await Bridge(ctx, $"test run --mode {mode} --filter {assembly} --filter-type assembly --async-tests true");
        if (start.ExitCode != 0) return ScriptResult.Fail("tests did not start, see log", start.ExitCode);

        var watch = Stopwatch.StartNew();
        while (watch.Elapsed < TimeSpan.FromMinutes(5))
        {
            await Task.Delay(2000, ctx.CancellationToken);
            var status = await Bridge(ctx, "test status");
            using var json = ParseLast(status.Stdout);     // null while Unity reloads its domain
            if (json == null || !json.RootElement.TryGetProperty("summary", out var summary) || summary.ValueKind != JsonValueKind.Object) continue;

            int total = summary.GetProperty("total").GetInt32(), passed = summary.GetProperty("passed").GetInt32(), failed = summary.GetProperty("failed").GetInt32();
            foreach (var test in json.RootElement.GetProperty("results").EnumerateArray().Where(t => t.GetProperty("status").GetString() == "Failed"))
                ctx.Log($"FAILED {test.GetProperty("fullName").GetString()}: {test.GetProperty("message").GetString()}");
            if (total == 0) return ScriptResult.Fail("no tests ran");
            return failed == 0 ? ScriptResult.Ok($"{passed}/{total} green") : ScriptResult.Fail($"{failed} of {total} failed, see log");
        }
        return ScriptResult.Fail("no result after 5 minutes");
    }

    static string PlayerExe(ScriptContext ctx)
    {
        var exe = ctx.ProjectPath("Builds", "Windows", "Kadenz.exe");
        return File.Exists(exe) ? exe : throw new ToolboxException("no release build yet: in Unity, Kadenz > Build > Windows Player");
    }

    static Task StartPlayer(ScriptContext ctx, string role, string log, ScreenRect place)
        => ctx.LaunchWindowAsync(PlayerExe(ctx),
            $"-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile \"{ctx.ProjectPath("Builds", $"toolbox_{log}.log")}\" {role}",
            place: place, windowClass: "UnityWndClass", windowTimeout: TimeSpan.FromSeconds(30));

    const string NotStarted = "not started: the build is outdated";

    /// <summary>
    /// Warns in a popup when game code or content changed after the build was made. False when the owner
    /// cancels it (or does not answer within two minutes).
    /// </summary>
    static async Task<bool> ConfirmIfOutdated(ScriptContext ctx)
    {
        // Kadenz.exe itself is a copied stub; the data folder is what a build rewrites.
        var data = Path.Combine(Path.GetDirectoryName(PlayerExe(ctx))!, "Kadenz_Data");
        var built = Directory.EnumerateFiles(data, "*", SearchOption.AllDirectories).Max(File.GetLastWriteTimeUtc);
        var changed = new DirectoryInfo(ctx.ProjectPath("Assets", "Kadenz")).EnumerateFiles("*", SearchOption.AllDirectories)
            .Where(f => !f.FullName.Contains(@"\Tests\") && !f.FullName.Contains(@"\Editor\")).Max(f => f.LastWriteTimeUtc);
        if (changed <= built) return true;

        ctx.Log($"outdated build: built {built.ToLocalTime():g}, last change {changed.ToLocalTime():g}");
        ctx.Status("outdated build, waiting for your answer");
        var text = "This game build is outdated: the latest changes are not in it.\n\n"
            + $"Built:  {built.ToLocalTime():dd.MM.yyyy HH:mm}\nLast change:  {changed.ToLocalTime():dd.MM.yyyy HH:mm}\n\n"
            + "To update it, in Unity: Kadenz > Build > Windows Player.\n\nStart the outdated version anyway?";
        // 1 = OK/Cancel, 48 = warning icon, 256 = Cancel is the default, 4096 = on top of all windows. Returns 1 for OK.
        const int started = 42;    // unlike 1, never the exit code of a PowerShell error
        var script = $"$ProgressPreference = 'SilentlyContinue'; if ((New-Object -ComObject WScript.Shell).Popup('{text}', 120, 'Kadenz: outdated build', {1 + 48 + 256 + 4096}) -eq 1) {{ exit {started} }}";
        var encoded = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script));
        var answer = await ctx.CaptureAsync("powershell.exe", $"-NoProfile -NonInteractive -EncodedCommand {encoded}");
        return answer.ExitCode == started;
    }

    static bool UdpPortInUse(int port)
        => System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveUdpListeners().Any(e => e.Port == port);

    static JsonDocument? ParseLast(string stdout)
    {
        var line = stdout.Split('\n').Select(l => l.Trim()).LastOrDefault(l => l.StartsWith('{'));
        if (line == null) return null;
        try { return JsonDocument.Parse(line); }
        catch (JsonException) { return null; }
    }
}
