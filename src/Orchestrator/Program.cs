using ComplianceAgent;
using Contracts;
using ListingsAgent;
using PricingAgent;
using Orchestrator;

var options = CliOptions.Parse(args);

if (options.ShowHelp)
{
	CliOptions.PrintHelp();
	return;
}

var parsed = QueryParser.Parse(options.Query);

var request = new BrokerRequest(
	Query: options.Query ?? "Find a 3-bed home under $1.2M near Bellevue",
	Location: options.Location ?? parsed.Location ?? "Bellevue",
	MaxBudget: options.MaxBudget ?? parsed.MaxBudget ?? 1_200_000m,
	Bedrooms: options.Bedrooms ?? parsed.Bedrooms ?? 3,
	Bathrooms: options.Bathrooms ?? parsed.Bathrooms ?? 2,
	PropertyType: options.PropertyType ?? parsed.PropertyType ?? "Single Family",
	MustHaves: options.MustHaves.Count == 0
		? new List<string> { "Garage", "Updated Kitchen" }
		: options.MustHaves
);

var logger = new OrchestratorLogger(options.Verbose, options.DebugLogs ? LogStyle.Debug : LogStyle.User);
IBrokerOrchestrator orchestrator;

var foundry = FoundryAgentsOptions.LoadFromEnvironment();
if (foundry.IsConfigured)
{
	orchestrator = new FoundryBrokerOrchestrator(foundry, logger);
}
else
{
	orchestrator = new BrokerOrchestrator(new IAgent[]
	{
		new ListingsAgent.ListingsAgent(),
		new PricingAgent.PricingAgent(),
		new ComplianceAgent.ComplianceAgent()
	}, logger);
}

var response = await orchestrator.HandleAsync(request, CancellationToken.None);

Console.WriteLine(response.Summary);
Console.WriteLine();
Console.WriteLine("Listings:");
foreach (var listing in response.Listings)
{
	Console.WriteLine($"- {listing.Address}, {listing.City} {listing.State} | {listing.Bedrooms}bd/{listing.Bathrooms}ba | {listing.Price:c0}");
}

if (response.Pricing is not null)
{
	Console.WriteLine();
	Console.WriteLine($"Pricing: {response.Pricing.EstimatedLow:c0} - {response.Pricing.EstimatedHigh:c0} ({response.Pricing.Confidence})");
}

if (response.ComplianceNotes.Count > 0)
{
	Console.WriteLine();
	Console.WriteLine("Compliance:");
	foreach (var note in response.ComplianceNotes)
	{
		Console.WriteLine($"- {note.Title} [{note.Severity}]: {note.Detail}");
	}
}

if (response.MissingData.Count > 0)
{
	Console.WriteLine();
	Console.WriteLine("Missing Data:");
	foreach (var item in response.MissingData)
	{
		Console.WriteLine($"- {item}");
	}
}
