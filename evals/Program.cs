using System.Diagnostics;
using System.Text.Json;
using PhraseCrafter.Evals;
using PhraseCrafter.Evals.Api;
using PhraseCrafter.Evals.Cases;
using PhraseCrafter.Evals.Results;


const string BaseUrl = "http://localhost:5098";

var label = args.Length > 0 ? args[0] : "unnamed run";
var runs = args.Length > 1 ? int.Parse(args[1]) : 1;

var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
var casesPath = Path.Combine(AppContext.BaseDirectory, "cases.json");
var caseFile = JsonSerializer.Deserialize<EvalCaseFile>(File.ReadAllText(casesPath), jsonOptions)
    ?? throw new InvalidOperationException("cases.json could not be read.");

using var http = new HttpClient { BaseAddress = new Uri(BaseUrl), Timeout = TimeSpan.FromMinutes(3) };

try
{
    await http.GetAsync("/");
}
catch (HttpRequestException)
{
    Console.WriteLine($"Backend not reachable at {BaseUrl}. Is it running?");
    return 1;
}

Console.WriteLine("Warming up model...");
await http.PostAsJsonAsync("/api/improve", new { text = "ok", tone = "sachlich", recipientCount = "single" }, jsonOptions);

var results = new List<EvalResult>();

foreach (var evalCase in caseFile.Cases)
{
    for (var run = 1; run <= runs; run++)
    {
        Console.Write($"Case {evalCase.Id}, run {run}... ");

        var stopwatch = Stopwatch.StartNew();
        using var response = await http.PostAsJsonAsync("/api/improve", evalCase.Request, jsonOptions);
        stopwatch.Stop();

        var status = (int)response.StatusCode;
        var rawBody = await response.Content.ReadAsStringAsync();
        var improveResponse = status == 200
            ? JsonSerializer.Deserialize<ImproveResponse>(rawBody, jsonOptions)
            : null;

        var check = ResponseChecker.Check(evalCase.Expect, status, improveResponse);
        results.Add(new EvalResult(evalCase, run, status, stopwatch.Elapsed, improveResponse, rawBody, check));

        Console.WriteLine(check.Passed ? (check.Warnings.Count > 0 ? "warning" : "ok") : "FAILED");
    }
}

var createdAt = DateTime.Now;
var reportDirectory = Path.Combine(Directory.GetCurrentDirectory(), "reports");
Directory.CreateDirectory(reportDirectory);

var fileName = $"{createdAt:yyyy-MM-dd_HH-mm}_{label.Replace(' ', '-')}.md";
var reportPath = Path.Combine(reportDirectory, fileName);
File.WriteAllText(reportPath, ReportWriter.Write(results, label, createdAt));

Console.WriteLine($"Report written to {reportPath}");
return 0;