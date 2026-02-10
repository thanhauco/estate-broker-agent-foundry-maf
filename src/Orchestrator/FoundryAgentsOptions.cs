namespace Orchestrator;

public sealed record FoundryAgentsOptions(
	string ProjectEndpoint,
	string ListingsAgentId,
	string PricingAgentId,
	string ComplianceAgentId)
{
	public bool IsConfigured =>
		!string.IsNullOrWhiteSpace(ProjectEndpoint)
		&& !string.IsNullOrWhiteSpace(ListingsAgentId)
		&& !string.IsNullOrWhiteSpace(PricingAgentId)
		&& !string.IsNullOrWhiteSpace(ComplianceAgentId);

	public static FoundryAgentsOptions LoadFromEnvironment()
	{
		return new FoundryAgentsOptions(
			ProjectEndpoint: Environment.GetEnvironmentVariable("PROJECT_ENDPOINT") ?? string.Empty,
			ListingsAgentId: Environment.GetEnvironmentVariable("LISTINGS_AGENT_ID") ?? string.Empty,
			PricingAgentId: Environment.GetEnvironmentVariable("PRICING_AGENT_ID") ?? string.Empty,
			ComplianceAgentId: Environment.GetEnvironmentVariable("COMPLIANCE_AGENT_ID") ?? string.Empty
		);
	}
}
