using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

// Real worker type; disposed datasource fails before networking. No database credentials.
internal static class WorkerObservabilityChecks
{
    internal static async Task<int> Run()
    {
        var assembly = Assembly.Load("Conflumix.Api");
        var workerType = assembly.GetType("Conflumix.Api.HavenMatchingWorker", true)!;
        var databaseType = assembly.GetType("ConflumixDatabase", true)!;
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var sink = new Capture();
        using var factory = LoggerFactory.Create(builder => builder.AddProvider(sink));
        var loggerType = typeof(Logger<>).MakeGenericType(workerType);
        var logger = Activator.CreateInstance(loggerType, factory)!;
        await using var source = NpgsqlDataSource.Create("Host=127.0.0.1;Port=1;Database=unused;Username=unused;Pooling=false");
        await source.DisposeAsync();
        var database = Activator.CreateInstance(databaseType, source)!;
        var services = new ServiceCollection();
        services.AddSingleton(databaseType, database);
        using var provider = services.BuildServiceProvider();
        var config = new ConfigurationBuilder().Build();
        using var worker = (BackgroundService)Activator.CreateInstance(workerType, provider, logger, config)!;
        await worker.StartAsync(cancellation.Token);
        var report = await sink.Cycle.Task.WaitAsync(TimeSpan.FromSeconds(8));
        using var cycle = JsonDocument.Parse(report);
        if (cycle.RootElement.GetProperty("outcome").GetString() != "failed")
            throw new Exception("Real worker must classify datasource failure before disposing its cycle.");
        cancellation.Cancel();
        await worker.StopAsync(CancellationToken.None);
        if (!sink.ScheduledEnabled) throw new Exception("Worker default scheduling changed.");
        var paused = new Capture();
        using var pausedFactory = LoggerFactory.Create(builder => builder.AddProvider(paused));
        var pausedConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
            ["Haven:Matching:ScheduledEnabled"] = "false"
        }).Build();
        using var pausedWorker = (BackgroundService)Activator.CreateInstance(workerType, provider,
            Activator.CreateInstance(loggerType, pausedFactory)!, pausedConfig)!;
        await pausedWorker.StartAsync(CancellationToken.None);
        await paused.Startup.Task.WaitAsync(TimeSpan.FromSeconds(8));
        await pausedWorker.StopAsync(CancellationToken.None);
        if (paused.ScheduledEnabled || paused.Cycle.Task.IsCompleted)
            throw new Exception("Paused worker attempted a cycle.");
        // A formatter-template test alone missed the deleted startup call site.
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "apps/api/Program.cs"))) root = root.Parent;
        if (root is null) throw new Exception("Repository source unavailable for startup wiring regression.");
        var startup = File.ReadAllText(Path.Combine(root.FullName, "apps/api/Program.cs"));
        if (!System.Text.RegularExpressions.Regex.IsMatch(startup,
            "(?m)^app\\.Logger\\.LogInformation\\(\"Scanner startup enabled \\{ScannerEnabled\\}\\.\", builder\\.Configuration\\.GetValue<bool>\\(\"MalwareScan:Enabled\"\\)\\);"))
            throw new Exception("Scanner startup observation is no longer wired to the real scanner setting.");
        Console.WriteLine("PASS real worker failure classification, default schedule and paused startup; no database connection.");
        return 4;
    }

    private sealed class Capture : ILoggerProvider, ILogger
    {
        internal readonly TaskCompletionSource<string> Cycle = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly TaskCompletionSource Startup = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal bool ScheduledEnabled;
        public ILogger CreateLogger(string category) => this;
        public void Dispose() { }
        public bool IsEnabled(LogLevel level) => true;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? error, Func<TState,Exception?,string> format)
        {
            if (state is not IEnumerable<KeyValuePair<string, object?>> fields) return;
            var data = fields.ToDictionary(pair => pair.Key, pair => pair.Value);
            if (data.TryGetValue("ScheduledEnabled", out var enabled)) {
                ScheduledEnabled = enabled is true; Startup.TrySetResult();
            }
            if (data.TryGetValue("{OriginalFormat}", out var template) &&
                template as string == "HAVEN matching cycle {Report}" && data["Report"] is string report)
                Cycle.TrySetResult(report);
        }
    }
}
