using Contracts;

namespace Orchestrator;

public sealed class BrokerOrchestrator : IBrokerOrchestrator
{
    private readonly IReadOnlyList<IAgent> _agents;
    private readonly OrchestratorLogger _logger;

    public BrokerOrchestrator(IReadOnlyList<IAgent> agents, OrchestratorLogger logger)
    {
        _agents = agents;
        _logger = logger;
    }

    public async Task<BrokerResponse> HandleAsync(BrokerRequest request, CancellationToken cancellationToken)
    {
        _logger.Step("Step 1/6: Understand your request");
        var context = new AgentContext(Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow);
        var agentRequest = new AgentRequest(request, context);

        _logger.Info("Working with 3 specialist agents: Listings, Pricing, Compliance");
        if (_logger.Style == LogStyle.Debug)
        {
            _logger.Info($"CorrelationId={context.CorrelationId}");
            _logger.Info($"Agents={string.Join(", ", _agents.Select(a => a.Name))}");
        }
        _logger.Info($"Your request: {request.Query}");
        _logger.Info($"Interpreted criteria: location={request.Location}, max budget={(request.MaxBudget is null ? "(not provided)" : request.MaxBudget.Value.ToString("c0"))}, beds={request.Bedrooms}, baths={request.Bathrooms}, type={request.PropertyType}");

        var missingDataEarly = GetMissingData(request);
        if (missingDataEarly.Count > 0)
        {
            _logger.Warn($"I may need more info: {string.Join(", ", missingDataEarly)}");
        }

        var overall = System.Diagnostics.Stopwatch.StartNew();

        async Task<AgentResponse> RunAgentAsync(IAgent agent)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            _logger.Step($"{agent.Name}: {DescribeAgentWork(agent.Name)}");
            try
            {
                if (_logger.Style == LogStyle.Debug)
                {
                    _logger.Step($"{agent.Name}: processing");
                }
                var result = await agent.HandleAsync(agentRequest, cancellationToken);

                if (_logger.Verbose)
                {
                    if (_logger.Style == LogStyle.Debug)
                    {
                        _logger.Step($"{agent.Name}: payload={DescribePayload(result.Payload)}");
                    }
                    else
                    {
                        _logger.Step($"{agent.Name}: Result — {DescribePayloadForUser(result.Payload)}");
                    }
                }

                _logger.Step(_logger.Style == LogStyle.Debug
                    ? $"{agent.Name}: ok ({sw.ElapsedMilliseconds} ms) :: {result.Summary}"
                    : $"{agent.Name}: Done — {result.Summary}");
                if (result.Warnings.Count > 0)
                {
                    foreach (var warning in result.Warnings)
                    {
                        _logger.Warn($"{agent.Name}: {warning}");
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.Error($"{agent.Name}: failed ({sw.ElapsedMilliseconds} ms)");
                _logger.Error(ex.GetType().Name + ": " + ex.Message);
                return new AgentResponse(agent.Name, "Agent failed", Payload: new object(), Warnings: new[] { "Agent execution failed" });
            }
        }

        _logger.Step("Step 2/6: Plan agent collaboration");
        _logger.Step($"I will ask {_agents.Count} agents in parallel.");

        _logger.Step("Step 3/6: Ask agents to work");
        var results = await Task.WhenAll(_agents.Select(RunAgentAsync));

        _logger.Step("Step 4/6: Collect results");
        _logger.Step($"All agents replied ({results.Length}/{_agents.Count}).");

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
                    if (_logger.Style == LogStyle.Debug)
                    {
                        _logger.Warn($"Merge: {result.AgentName} -> unrecognized payload '{result.Payload.GetType().Name}'");
                    }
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

        overall.Stop();
        if (_logger.Style == LogStyle.Debug)
        {
            _logger.Info($"Synthesis: listings={listings.Count}, compliance={complianceNotes.Count}, pricing={(pricing is null ? "none" : "yes")}");
            _logger.Info($"Orchestration finished ({overall.ElapsedMilliseconds} ms)");
        }
        else
        {
            _logger.Info("Done. Here is the consolidated answer.");
        }

        if (_logger.Verbose)
        {
            _logger.Info("Debug steps (for developers):");
            _logger.Info("- Breakpoint: BrokerOrchestrator.HandleAsync");
            _logger.Info("- Breakpoint: each agent HandleAsync");
            _logger.Info("- Use --debugLogs with --verbose for timestamped logs");

            _logger.Info("Collaboration steps:");
            _logger.Info("- Update diagrams in docs/diagrams/*.mmd then regenerate PNGs");
            _logger.Info("- Add tests and run 'dotnet test'");
        }

        var summary = BuildSummary(request, listings, pricing, complianceNotes, missingData);
        return new BrokerResponse(listings, pricing, complianceNotes, missingData, summary);
    }

    private static string DescribePayload(object payload)
    {
        return payload switch
        {
            List<Listing> listings => $"List<Listing>(count={listings.Count})",
            PricingGuidance pricing => $"PricingGuidance({pricing.EstimatedLow:c0}-{pricing.EstimatedHigh:c0}, confidence={pricing.Confidence})",
            List<ComplianceNotice> notes => $"List<ComplianceNotice>(count={notes.Count})",
            _ => payload.GetType().Name
        };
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
