namespace Contracts;

public sealed record BrokerRequest(
	string Query,
	string Location,
	decimal? MaxBudget,
	int? Bedrooms,
	int? Bathrooms,
	string PropertyType,
	IReadOnlyList<string> MustHaves
);

public sealed record Listing(
	string ListingId,
	string Address,
	string City,
	string State,
	decimal Price,
	int Bedrooms,
	int Bathrooms,
	string PropertyType
);

public sealed record PricingGuidance(
	decimal EstimatedLow,
	decimal EstimatedHigh,
	string Rationale,
	string Confidence
);

public sealed record ComplianceNotice(
	string Title,
	string Detail,
	string Severity
);

public sealed record BrokerResponse(
	IReadOnlyList<Listing> Listings,
	PricingGuidance? Pricing,
	IReadOnlyList<ComplianceNotice> ComplianceNotes,
	IReadOnlyList<string> MissingData,
	string Summary
);

public sealed record AgentContext(
	string CorrelationId,
	DateTimeOffset RequestTimeUtc
);

public sealed record AgentRequest(
	BrokerRequest BrokerRequest,
	AgentContext Context
);

public sealed record AgentResponse(
	string AgentName,
	string Summary,
	object Payload,
	IReadOnlyList<string> Warnings
);

public interface IAgent
{
	string Name { get; }
	Task<AgentResponse> HandleAsync(AgentRequest request, CancellationToken cancellationToken);
}
