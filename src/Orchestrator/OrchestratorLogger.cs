namespace Orchestrator;

public sealed class OrchestratorLogger
{
    public bool Verbose { get; }
    public LogStyle Style { get; }

    public OrchestratorLogger(bool verbose, LogStyle style = LogStyle.User)
    {
        Verbose = verbose;
        Style = style;
    }

    public void Info(string message) => Write("INFO", message, always: Verbose);
    public void Step(string message) => Write("STEP", message, always: Verbose);
    public void Warn(string message) => Write("WARN", message, always: Verbose);
    public void Error(string message) => Write("ERR ", message, always: true);

    private void Write(string level, string message, bool always)
    {
        if (!always)
        {
            return;
        }

        if (Style == LogStyle.Debug)
        {
            Console.WriteLine($"[{DateTimeOffset.UtcNow:HH:mm:ss}Z] {level} {message}");
            return;
        }

        // User-friendly style: show narrative steps without timestamps/levels.
        // Keep errors/warnings clearly labeled.
        if (level.Trim() == "ERR")
        {
            Console.WriteLine($"ERROR: {message}");
        }
        else if (level == "WARN")
        {
            Console.WriteLine($"NOTE: {message}");
        }
        else
        {
            Console.WriteLine(message);
        }
    }
}

public enum LogStyle
{
    User = 0,
    Debug = 1
}
