namespace Orchestrator;

public sealed record CliOptions(
    bool Verbose,
    bool DebugLogs,
    bool ShowHelp,
    string? Query,
    string? Location,
    decimal? MaxBudget,
    int? Bedrooms,
    int? Bathrooms,
    string? PropertyType,
    List<string> MustHaves
)
{
    public static CliOptions Parse(string[] args)
    {
        var verbose = false;
        var debugLogs = false;
        var showHelp = false;

        string? query = null;
        string? location = null;
        decimal? maxBudget = null;
        int? bedrooms = null;
        int? bathrooms = null;
        string? propertyType = null;
        var mustHaves = new List<string>();

        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];
            switch (a)
            {
                case "--verbose":
                case "-v":
                    verbose = true;
                    break;
                case "--debugLogs":
                    debugLogs = true;
                    break;
                case "--help":
                case "-h":
                case "/?":
                    showHelp = true;
                    break;
                case "--query":
                    query = NextValue(args, ref i);
                    break;
                case "--location":
                    location = NextValue(args, ref i);
                    break;
                case "--maxBudget":
                    {
                        var raw = NextValue(args, ref i);
                        if (decimal.TryParse(raw, out var parsed))
                        {
                            maxBudget = parsed;
                        }
                        break;
                    }
                case "--bedrooms":
                    {
                        var raw = NextValue(args, ref i);
                        if (int.TryParse(raw, out var parsed))
                        {
                            bedrooms = parsed;
                        }
                        break;
                    }
                case "--bathrooms":
                    {
                        var raw = NextValue(args, ref i);
                        if (int.TryParse(raw, out var parsed))
                        {
                            bathrooms = parsed;
                        }
                        break;
                    }
                case "--propertyType":
                    propertyType = NextValue(args, ref i);
                    break;
                case "--mustHave":
                    mustHaves.Add(NextValue(args, ref i));
                    break;
            }
        }

        return new CliOptions(verbose, debugLogs, showHelp, query, location, maxBudget, bedrooms, bathrooms, propertyType, mustHaves);
    }

    public static void PrintHelp()
    {
        Console.WriteLine("Real-Estate Broker Orchestrator");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  dotnet run --project src/Orchestrator/Orchestrator.csproj -- [options]");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  -v, --verbose                 Print orchestration steps, timing, and tips");
        Console.WriteLine("  --debugLogs                   Use technical timestamped logs (with --verbose)");
        Console.WriteLine("  -h, --help                    Show help");
        Console.WriteLine("  --query <text>                Natural language request");
        Console.WriteLine("  --location <text>             City/area");
        Console.WriteLine("  --maxBudget <number>          Max budget (e.g., 1200000)");
        Console.WriteLine("  --bedrooms <number>           Bedrooms");
        Console.WriteLine("  --bathrooms <number>          Bathrooms");
        Console.WriteLine("  --propertyType <text>         Property type");
        Console.WriteLine("  --mustHave <text>             Repeatable (e.g., --mustHave Garage)");
        Console.WriteLine();
        Console.WriteLine("Examples:");
        Console.WriteLine("  dotnet run --project src/Orchestrator/Orchestrator.csproj -- -v --location Bellevue --maxBudget 1200000 --bedrooms 3");
    }

    private static string NextValue(string[] args, ref int index)
    {
        if (index + 1 >= args.Length)
        {
            return string.Empty;
        }

        index++;
        return args[index];
    }
}
