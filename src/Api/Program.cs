using ComplianceAgent;
using Contracts;
using ListingsAgent;
using Microsoft.AspNetCore.Http.Json;
using Orchestrator;
using PricingAgent;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JsonOptions>(o =>
{
	o.SerializerOptions.WriteIndented = true;
});

builder.Services.AddSingleton<IAgent[]>(sp =>
{
	return new IAgent[]
	{
		new ListingsAgent.ListingsAgent(),
		new PricingAgent.PricingAgent(),
		new ComplianceAgent.ComplianceAgent()
	};
});

builder.Services.AddSingleton<IBrokerOrchestrator>(sp =>
{
	// API logs are typically handled by the host; keep orchestrator logger quiet.
	var logger = new OrchestratorLogger(verbose: false);

	var foundry = FoundryAgentsOptions.LoadFromEnvironment();
	if (foundry.IsConfigured)
	{
		return new FoundryBrokerOrchestrator(foundry, logger);
	}

	var agents = sp.GetRequiredService<IAgent[]>();
	return new BrokerOrchestrator(agents, logger);
});

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/broker", async (BrokerRequestInput input, IBrokerOrchestrator orchestrator, CancellationToken ct) =>
{
	var parsed = QueryParser.Parse(input.Query);

	var request = new BrokerRequest(
		Query: input.Query ?? string.Empty,
		Location: input.Location ?? parsed.Location ?? string.Empty,
		MaxBudget: input.MaxBudget ?? parsed.MaxBudget,
		Bedrooms: input.Bedrooms ?? parsed.Bedrooms,
		Bathrooms: input.Bathrooms ?? parsed.Bathrooms,
		PropertyType: input.PropertyType ?? parsed.PropertyType ?? "",
		MustHaves: input.MustHaves ?? Array.Empty<string>()
	);

	var response = await orchestrator.HandleAsync(request, ct);
	return Results.Ok(response);
});

app.Run();

public sealed record BrokerRequestInput(
	string? Query,
	string? Location,
	decimal? MaxBudget,
	int? Bedrooms,
	int? Bathrooms,
	string? PropertyType,
	IReadOnlyList<string>? MustHaves
);
