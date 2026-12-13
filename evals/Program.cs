using System.Diagnostics;
using System.Text.Json;
using PhraseCrafter.Evals;
using PhraseCrafter.Evals.Api;
using PhraseCrafter.Evals.Cases;
using PhraseCrafter.Evals.Checks;
using PhraseCrafter.Evals.Results;

const string BaseUrl = "http://localhost:5098";
string[] knownSuites = ["improve", "rephrase"];

var label = args.Length > 0 ? args[0] : "unnamed run";
var runs = args.Length > 1 ? int.Parse(args[1]) : 1;
string[] suites = args.Length > 2 ? [args[2]] : knownSuites;

if (suites.Except(knownSuites).Any())
{
    Console.WriteLine($"Unknown suite. Allowed: {string.Join(", ", knownSuites)}");
    return 1;
}

var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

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

foreach (var suite in suites)
{
    foreach (var evalCase in LoadCases(suite))
    {
        for (var run = 1; run <= runs; run++)
        {
            Console.Write($"{suite} case {evalCase.Id}, run {run}... ");

            var stopwatch = Stopwatch.StartNew();
            using var response = await http.PostAsJsonAsync($"/api/{suite}", evalCase.Request, jsonOptions);
            stopwatch.Stop();

            var status = (int)response.StatusCode;
            var rawBody = await response.Content.ReadAsStringAsync();
            var emailResponse = status == 200
                ? JsonSerializer.Deserialize<EmailResponse>(rawBody, jsonOptions)
                : null;

            var check = EmailChecker.Check(evalCase.Expect, status, emailResponse);
            if (suite == "rephrase")
            {
                check = check.Combine(RephraseChecker.Check(evalCase, status, emailResponse));
            }
            results.Add(new EvalResult(suite, evalCase, run, status, stopwatch.Elapsed, emailResponse, rawBody, check));

            Console.WriteLine(check.Passed ? (check.Warnings.Count > 0 ? "warning" : "ok") : "FAILED");
        }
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

IReadOnlyList<EvalCase> LoadCases(string suite)
{
    var path = Path.Combine(AppContext.BaseDirectory, $"{suite}-cases.json");
    var caseFile = JsonSerializer.Deserialize<EvalCaseFile>(File.ReadAllText(path), jsonOptions)
        ?? throw new InvalidOperationException($"{suite}-cases.json could not be read.");
    return caseFile.Cases;
}