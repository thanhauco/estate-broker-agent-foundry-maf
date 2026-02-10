using Contracts;

namespace PricingAgent;

public sealed class PricingAgent : IAgent
{
	public string Name => "PricingAgent";

	public Task<AgentResponse> HandleAsync(AgentRequest request, CancellationToken cancellationToken)
	{
		var criteria = request.BrokerRequest;
		var basePrice = criteria.MaxBudget ?? 1_000_000m;
		var low = basePrice * 0.92m;
		var high = basePrice * 1.08m;
		var confidence = criteria.Location is null or "" ? "Low" : "Medium";
		var rationale = "Range based on budget signal and typical neighborhood variance.";

		var guidance = new PricingGuidance(low, high, rationale, confidence);
		var warnings = new List<string>();
		if (criteria.MaxBudget is null)
		{
			warnings.Add("No max budget provided; pricing range is a broad estimate.");
		}

		var response = new AgentResponse(
			Name,
			$"Estimated pricing range ${low:n0} - ${high:n0}.",
			guidance,
			warnings
		);

		return Task.FromResult(response);
	}
}
