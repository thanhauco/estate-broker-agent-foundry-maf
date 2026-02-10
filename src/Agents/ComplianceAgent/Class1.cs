using Contracts;

namespace ComplianceAgent;

public sealed class ComplianceAgent : IAgent
{
	public string Name => "ComplianceAgent";

	public Task<AgentResponse> HandleAsync(AgentRequest request, CancellationToken cancellationToken)
	{
		var notices = new List<ComplianceNotice>
		{
			new("Disclosure", "Verify seller disclosures and local inspection requirements.", "Medium"),
			new("Fair Housing", "Avoid steering; present options based on stated criteria.", "High")
		};

		if (string.IsNullOrWhiteSpace(request.BrokerRequest.Location))
		{
			notices.Add(new ComplianceNotice(
				"Location Needed",
				"Local compliance requirements vary by jurisdiction; provide a city or county.",
				"High"
			));
		}

		var response = new AgentResponse(
			Name,
			$"Returned {notices.Count} compliance notes.",
			notices,
			Array.Empty<string>()
		);

		return Task.FromResult(response);
	}
}
