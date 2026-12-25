// Runs the unit and integration tests with coverage, merges both reports and fails when line or
// branch coverage drops below the threshold. Integration tests need Docker running.
//
//   dotnet run build/coverage.cs            (threshold 100)
//   dotnet run build/coverage.cs -- 95
//
// The HTML report ends up in coverage/report/index.html.

// This script is only ever run, never published. Turning native AOT off (the default for single-file scripts)
// keeps its compiler package, and any security advisory against it, out of the restore.
#:property PublishAot=false

using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

var threshold = args.Length > 0 ? double.Parse(args[0], CultureInfo.InvariantCulture) : 100;
string[] testProjects = ["tests/QuickBite.UnitTests", "tests/QuickBite.IntegrationTests"];

if (Directory.Exists("coverage"))
{
    Directory.Delete("coverage", recursive: true);
}

Run("dotnet", "build", "QuickBite.slnx", "-c", "Release");

foreach (var project in testProjects)
{
    Run("dotnet", "test", "--project", project, "-c", "Release", "--no-build",
        "--results-directory", $"coverage/raw/{Path.GetFileName(project)}",
        "--coverlet", "--coverlet-output-format", "cobertura",
        "--coverlet-include", "[QuickBite.*]*",
        "--coverlet-exclude", "[QuickBite.*Tests]*",
        "--coverlet-exclude-by-file", "**/Migrations/*.cs",
        "--coverlet-exclude-by-attribute", "GeneratedCodeAttribute",
        "--coverlet-exclude-by-attribute", "CompilerGeneratedAttribute",
        "--coverlet-exclude-by-attribute", "ExcludeFromCodeCoverageAttribute");
}

Run("dotnet", "reportgenerator", "-reports:coverage/raw/**/*.xml", "-targetdir:coverage/report",
    "-reporttypes:Html;JsonSummary;TextSummary", "-filefilters:-*.g.cs", "-verbosity:Warning");

using var summary = JsonDocument.Parse(File.ReadAllText("coverage/report/Summary.json"));
var totals = summary.RootElement.GetProperty("summary");
var line = totals.GetProperty("linecoverage").GetDouble();
var branch = totals.GetProperty("branchcoverage").GetDouble();

Console.WriteLine();
Console.WriteLine($"Line coverage:   {line}%");
Console.WriteLine($"Branch coverage: {branch}%");
Console.WriteLine($"Threshold:       {threshold}%");

if (line < threshold || branch < threshold)
{
    Console.WriteLine("Coverage is below the threshold. See coverage/report/index.html for the uncovered lines.");
    return 1;
}

Console.WriteLine("Coverage gate passed.");
return 0;

static void Run(string fileName, params string[] arguments)
{
    Console.WriteLine($"> {fileName} {string.Join(' ', arguments)}");
    using var process = Process.Start(new ProcessStartInfo(fileName, arguments)) ?? throw new InvalidOperationException($"Could not start {fileName}.");
    process.WaitForExit();

    if (process.ExitCode != 0)
    {
        throw new InvalidOperationException($"'{fileName} {arguments[0]}' failed with exit code {process.ExitCode}.");
    }
}
