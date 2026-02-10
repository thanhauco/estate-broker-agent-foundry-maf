using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.AI.Agents.Persistent;
using Azure.AI.Projects;
using Azure.Identity;
using Contracts;

namespace Orchestrator;

public sealed class FoundryBrokerOrchestrator : IBrokerOrchestrator
{
	private readonly FoundryAgentsOptions _options;
	private readonly PersistentAgentsClient _agents;
	private readonly OrchestratorLogger _logger;
	private readonly JsonSerializerOptions _json;

	public FoundryBrokerOrchestrator(FoundryAgentsOptions options, OrchestratorLogger logger)
	{
		if (!options.IsConfigured)
		{
			throw new InvalidOperationException(
				"Azure AI Foundry Agents are not configured. Set PROJECT_ENDPOINT, LISTINGS_AGENT_ID, PRICING_AGENT_ID, COMPLIANCE_AGENT_ID.");
		}

		_options = options;
		_logger = logger;
		_json = new JsonSerializerOptions
		{
			PropertyNameCaseInsensitive = true,
			NumberHandling = JsonNumberHandling.AllowReadingFromString
		};

		var projectClient = new AIProjectClient(new Uri(_options.ProjectEndpoint), new DefaultAzureCredential());
		_agents = projectClient.GetPersistentAgentsClient();
	}

	public async Task<BrokerResponse> HandleAsync(BrokerRequest request, CancellationToken cancellationToken)
	{
		_logger.Step("Step 1/6: Understand your request");
		_logger.Info("Using Azure AI Foundry Persistent Agents (MAF)");
		_logger.Info("Working with 3 specialist agents: Listings, Pricing, Compliance");
		_logger.Info($"Your request: {request.Query}");
		_logger.Info(
			$"Interpreted criteria: location={request.Location}, max budget={(request.MaxBudget is null ? "(not provided)" : request.MaxBudget.Value.ToString("c0"))}, beds={request.Bedrooms}, baths={request.Bathrooms}, type={request.PropertyType}");

		var missingDataEarly = GetMissingData(request);
		if (missingDataEarly.Count > 0)
		{
			_logger.Warn($"I may need more info: {string.Join(", ", missingDataEarly)}");
		}

		_logger.Step("Step 2/6: Plan agent collaboration");
		_logger.Step("I will ask 3 agents in parallel.");

		_logger.Step("Step 3/6: Ask agents to work");
		var listingsTask = RunListingsAgentAsync(request, cancellationToken);
		var pricingTask = RunPricingAgentAsync(request, cancellationToken);
		var complianceTask = RunComplianceAgentAsync(request, cancellationToken);

		await Task.WhenAll(listingsTask, pricingTask, complianceTask);
		var results = new[] { listingsTask.Result, pricingTask.Result, complianceTask.Result };

		_logger.Step("Step 4/6: Collect results");
		_logger.Step("All agents replied (3/3).");

		_logger.Step("Step 5/6: Combine results into one answer");

		var listings = new List<Listing>();
		var complianceNotes = new List<ComplianceNotice>();
		PricingGuidance? pricing = null;
		var missingData = GetMissingData(request);

		foreach (var result in results)
		{
			switch (result.Payload)
			{
				case List<Listing> agentListings:
					_logger.Step($"Combined: added {agentListings.Count} listings.");
					listings.AddRange(agentListings);
					break;
				case PricingGuidance guidance:
					_logger.Step($"Combined: pricing range {guidance.EstimatedLow:c0}-{guidance.EstimatedHigh:c0} (confidence: {guidance.Confidence}).");
					pricing = guidance;
					break;
				case List<ComplianceNotice> notes:
					_logger.Step($"Combined: added {notes.Count} compliance notes.");
					complianceNotes.AddRange(notes);
					break;
				default:
					break;
			}
		}

		_logger.Step("Step 6/6: Final checks (compliance + missing info)");
		if (missingData.Count > 0)
		{
			_logger.Warn($"Missing info: {string.Join(", ", missingData)}");
		}
		if (complianceNotes.Any(n => string.Equals(n.Severity, "High", StringComparison.OrdinalIgnoreCase)))
		{
			_logger.Warn("Important compliance note included (high severity). Please review.");
		}

		_logger.Info("Done. Here is the consolidated answer.");
		var summary = BuildSummary(request, listings, pricing, complianceNotes, missingData);
		return new BrokerResponse(listings, pricing, complianceNotes, missingData, summary);
	}

	private async Task<AgentResponse> RunListingsAgentAsync(BrokerRequest request, CancellationToken ct)
	{
		return await RunFoundryAgentAsync(
			agentName: "ListingsAgent",
			agentId: _options.ListingsAgentId,
			prompt: BuildListingsPrompt(request),
			parsePayload: text => TryParseJsonArray(text, out List<Listing>? listings, out var error)
				? (Payload: (object)listings!, Warning: (string?)null)
				: (Payload: (object)new List<Listing>(), Warning: error),
			ct: ct);
	}

	private async Task<AgentResponse> RunPricingAgentAsync(BrokerRequest request, CancellationToken ct)
	{
		return await RunFoundryAgentAsync(
			agentName: "PricingAgent",
			agentId: _options.PricingAgentId,
			prompt: BuildPricingPrompt(request),
			parsePayload: text => TryParseJsonObject(text, out PricingGuidance? pricing, out var error)
				? (Payload: (object)pricing!, Warning: (string?)null)
				: (Payload: (object)new PricingGuidance(0m, 0m, "", "Low"), Warning: error),
			ct: ct);
	}

	private async Task<AgentResponse> RunComplianceAgentAsync(BrokerRequest request, CancellationToken ct)
	{
		return await RunFoundryAgentAsync(
			agentName: "ComplianceAgent",
			agentId: _options.ComplianceAgentId,
			prompt: BuildCompliancePrompt(request),
			parsePayload: text => TryParseJsonArray(text, out List<ComplianceNotice>? notes, out var error)
				? (Payload: (object)notes!, Warning: (string?)null)
				: (Payload: (object)new List<ComplianceNotice>(), Warning: error),
			ct: ct);
	}

	private async Task<AgentResponse> RunFoundryAgentAsync(
		string agentName,
		string agentId,
		string prompt,
		Func<string, (object Payload, string? Warning)> parsePayload,
		CancellationToken ct)
	{
		var sw = System.Diagnostics.Stopwatch.StartNew();
		_logger.Step($"{agentName}: {DescribeAgentWork(agentName)}");
		try
		{
			var threadResponse = await _agents.Threads.CreateThreadAsync(cancellationToken: ct);
			var threadId = threadResponse.Value.Id;
			await _agents.Messages.CreateMessageAsync(threadId, MessageRole.User, prompt, cancellationToken: ct);

			var runResponse = await _agents.Runs.CreateRunAsync(threadId, agentId, cancellationToken: ct);
			var run = runResponse.Value;
			while (run.Status == RunStatus.Queued || run.Status == RunStatus.InProgress)
			{
				await Task.Delay(500, ct);
				var pollResponse = await _agents.Runs.GetRunAsync(threadId, run.Id, cancellationToken: ct);
				run = pollResponse.Value;
			}

			if (run.Status != RunStatus.Completed)
			{
				string message = run.LastError?.Message ?? $"Run ended with status {run.Status}";
				_logger.Error($"{agentName}: failed ({sw.ElapsedMilliseconds} ms)");
				_logger.Error(message);
				return new AgentResponse(agentName, "Agent failed", Payload: new object(), Warnings: new string[] { message });
			}

			var responseText = await ReadAgentResponseTextAsync(threadId, ct);
			var parsed = parsePayload(responseText);
			var warnings = new List<string>();
			if (!string.IsNullOrWhiteSpace(parsed.Warning))
			{
				warnings.Add(parsed.Warning!);
			}

			if (_logger.Verbose)
			{
				_logger.Step($"{agentName}: Result — {DescribePayloadForUser(parsed.Payload)}");
			}

			_logger.Step($"{agentName}: Done — Completed via Foundry agent run.");
			return new AgentResponse(agentName, "Completed via Azure AI Foundry agent.", parsed.Payload, warnings);
		}
		catch (Exception ex)
		{
			_logger.Error($"{agentName}: failed ({sw.ElapsedMilliseconds} ms)");
			_logger.Error(ex.GetType().Name + ": " + ex.Message);
			return new AgentResponse(agentName, "Agent failed", Payload: new object(), Warnings: new[] { "Agent execution failed" });
		}
	}

	private async Task<string> ReadAgentResponseTextAsync(string threadId, CancellationToken ct)
	{
		var sb = new StringBuilder();
		await foreach (var msg in _agents.Messages.GetMessagesAsync(threadId, order: ListSortOrder.Ascending, cancellationToken: ct))
		{
			if (msg.Role != MessageRole.Agent)
			{
				continue;
			}

			foreach (var item in msg.ContentItems)
			{
				if (item is MessageTextContent text)
				{
					sb.Append(text.Text);
				}
			}
		}

		return sb.ToString();
	}

	private string BuildListingsPrompt(BrokerRequest request)
	{
		var requestJson = JsonSerializer.Serialize(request, _json);
		return $$"""
You are the Listings specialist.

Return ONLY valid JSON (no markdown, no code fences, no commentary).

Output format: a JSON array of Listing objects:
[
  {
    \"listingId\": \"string\",
    \"address\": \"string\",
    \"city\": \"string\",
    \"state\": \"string\",
    \"price\": 123456,
    \"bedrooms\": 3,
    \"bathrooms\": 2,
    \"propertyType\": \"Single Family|Townhouse|Condo|...\"
  }
]

Buyer request JSON:
{{requestJson}}
""";
	}

	private string BuildPricingPrompt(BrokerRequest request)
	{
		var requestJson = JsonSerializer.Serialize(request, _json);
		return $$"""
You are the Pricing specialist.

Return ONLY valid JSON (no markdown, no code fences, no commentary).

Output format: a single PricingGuidance object:
{
  \"estimatedLow\": 900000,
  \"estimatedHigh\": 1100000,
  \"rationale\": \"short explanation\",
  \"confidence\": \"Low|Medium|High\"
}

Buyer request JSON:
{{requestJson}}
""";
	}

	private string BuildCompliancePrompt(BrokerRequest request)
	{
		var requestJson = JsonSerializer.Serialize(request, _json);
		return $$"""
You are the Compliance specialist.

Return ONLY valid JSON (no markdown, no code fences, no commentary).

Output format: a JSON array of ComplianceNotice objects:
[
  {
    \"title\": \"string\",
    \"detail\": \"string\",
    \"severity\": \"Low|Medium|High\"
  }
]

Buyer request JSON:
{{requestJson}}
""";
	}

	private bool TryParseJsonArray<T>(string text, out List<T>? items, out string? error)
	{
		items = null;
		error = null;
		var json = ExtractJson(text, preferArray: true);
		if (json is null)
		{
			error = "Agent response did not contain a JSON array.";
			return false;
		}

		try
		{
			items = JsonSerializer.Deserialize<List<T>>(json, _json);
			if (items is null)
			{
				error = "JSON parsed but was null.";
				return false;
			}

			return true;
		}
		catch (Exception ex)
		{
			error = $"Failed to parse JSON array: {ex.Message}";
			return false;
		}
	}

	private bool TryParseJsonObject<T>(string text, out T? item, out string? error)
	{
		item = default;
		error = null;
		var json = ExtractJson(text, preferArray: false);
		if (json is null)
		{
			error = "Agent response did not contain a JSON object.";
			return false;
		}

		try
		{
			item = JsonSerializer.Deserialize<T>(json, _json);
			if (item is null)
			{
				error = "JSON parsed but was null.";
				return false;
			}

			return true;
		}
		catch (Exception ex)
		{
			error = $"Failed to parse JSON object: {ex.Message}";
			return false;
		}
	}

	private static string? ExtractJson(string text, bool preferArray)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}

		if (preferArray)
		{
			var start = text.IndexOf('[');
			var end = text.LastIndexOf(']');
			if (start >= 0 && end > start)
			{
				return text.Substring(start, end - start + 1);
			}
		}
		else
		{
			var start = text.IndexOf('{');
			var end = text.LastIndexOf('}');
			if (start >= 0 && end > start)
			{
				return text.Substring(start, end - start + 1);
			}
		}

		// Fallback: try the other shape
		var objStart = text.IndexOf('{');
		var objEnd = text.LastIndexOf('}');
		if (objStart >= 0 && objEnd > objStart)
		{
			return text.Substring(objStart, objEnd - objStart + 1);
		}
		var arrStart = text.IndexOf('[');
		var arrEnd = text.LastIndexOf(']');
		if (arrStart >= 0 && arrEnd > arrStart)
		{
			return text.Substring(arrStart, arrEnd - arrStart + 1);
		}

		return null;
	}

	private static string DescribePayloadForUser(object payload)
	{
		return payload switch
		{
			List<Listing> listings => $"{listings.Count} listing(s) found",
			PricingGuidance pricing => $"estimated range {pricing.EstimatedLow:c0} to {pricing.EstimatedHigh:c0} (confidence: {pricing.Confidence})",
			List<ComplianceNotice> notes => $"{notes.Count} compliance note(s)",
			_ => "result ready"
		};
	}

	private static string DescribeAgentWork(string agentName)
	{
		return agentName switch
		{
			"ListingsAgent" => "Searching for matching listings",
			"PricingAgent" => "Estimating a reasonable price range",
			"ComplianceAgent" => "Checking key compliance/disclosure considerations",
			_ => "Working"
		};
	}

	private static List<string> GetMissingData(BrokerRequest request)
	{
		var missing = new List<string>();
		if (string.IsNullOrWhiteSpace(request.Location))
		{
			missing.Add("Location");
		}

		if (request.MaxBudget is null)
		{
			missing.Add("MaxBudget");
		}

		if (request.Bedrooms is null)
		{
			missing.Add("Bedrooms");
		}

		return missing;
	}

	private static string BuildSummary(
		BrokerRequest request,
		IReadOnlyList<Listing> listings,
		PricingGuidance? pricing,
		IReadOnlyList<ComplianceNotice> complianceNotes,
		IReadOnlyList<string> missingData)
	{
		var summary = new List<string>
		{
			$"Request: {request.Query}",
			$"Listings: {listings.Count}",
			pricing is null ? "Pricing: Not available" : $"Pricing: {pricing.EstimatedLow:c0}-{pricing.EstimatedHigh:c0}",
			$"Compliance notes: {complianceNotes.Count}"
		};

		if (missingData.Count > 0)
		{
			summary.Add($"Missing: {string.Join(", ", missingData)}");
		}

		return string.Join(" | ", summary);
	}
}
