using System.Text.Json;
using System.Text.RegularExpressions;

namespace ZenDeck.Services;

public sealed class BugReport
{
    public string Number { get; set; } = "";
    public string Project { get; set; } = "ZenDeck";
    public string ProjectLocation { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Steps { get; set; } = "";
    public string Observed { get; set; } = "";
    public string Expected { get; set; } = "";
    public string Details { get; set; } = "";
    public string Severity { get; set; } = "Major";
    public string Priority { get; set; } = "Normal";
    public string Status { get; set; } = "New";
    public string Tags { get; set; } = "";
    public DateTime Created { get; set; } = DateTime.Now;
}

public static class BugReportStore
{
    public static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ZenDeckData", "BugReports");

    public static string Save(BugReport report)
    {
        var project = Slug(report.Project, "ZenDeck");
        var projectDirectory = Path.Combine(Root, project);
        Directory.CreateDirectory(projectDirectory);
        var next = Directory.GetDirectories(projectDirectory, "BUG-*").Length + 1;
        report.Number = $"BUG-{next:0000}";
        var directory = Path.Combine(projectDirectory, $"{report.Number}-{Slug(report.Summary, "untitled")}");
        Directory.CreateDirectory(directory);
        Directory.CreateDirectory(Path.Combine(directory, "screenshots"));
        Directory.CreateDirectory(Path.Combine(directory, "attachments"));
        File.WriteAllText(Path.Combine(directory, "report.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        File.WriteAllText(Path.Combine(directory, "report.md"), Markdown(report));
        return directory;
    }

    public static IReadOnlyList<BugReport> LoadAll()
    {
        if (!Directory.Exists(Root)) return [];
        return Directory.GetFiles(Root, "report.json", SearchOption.AllDirectories)
            .Select(path => { try { return JsonSerializer.Deserialize<BugReport>(File.ReadAllText(path)); } catch { return null; } })
            .Where(report => report is not null).Cast<BugReport>().OrderByDescending(report => report.Created).ToList();
    }

    private static string Slug(string value, string fallback)
    {
        var slug = Regex.Replace(value.ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');
        return string.IsNullOrWhiteSpace(slug) ? fallback : slug[..Math.Min(slug.Length, 48)];
    }

    private static string Markdown(BugReport bug) => $"""
        # {bug.Number}: {bug.Summary}

        Project: {bug.Project}
        Project Location: {bug.ProjectLocation}
        Created: {bug.Created:O}
        Severity: {bug.Severity}
        Priority: {bug.Priority}
        Status: {bug.Status}
        Tags: {bug.Tags}

        ## Steps to Reproduce

        {bug.Steps}

        ## Observed Result

        {bug.Observed}

        ## Expected Result

        {bug.Expected}

        ## Details

        {bug.Details}
        """;
}
