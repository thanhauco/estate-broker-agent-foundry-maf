using Contracts;

namespace ListingsAgent;

public sealed class ListingsAgent : IAgent
{
	public string Name => "ListingsAgent";

	public Task<AgentResponse> HandleAsync(AgentRequest request, CancellationToken cancellationToken)
	{
		var criteria = request.BrokerRequest;
		var city = string.IsNullOrWhiteSpace(criteria.Location) ? "Unknown" : criteria.Location.Trim();
		var targetPrice = criteria.MaxBudget ?? 950_000m;
		var bedrooms = criteria.Bedrooms ?? 3;
		var bathrooms = criteria.Bathrooms ?? 2;
		var propertyType = string.IsNullOrWhiteSpace(criteria.PropertyType) ? "Single Family" : criteria.PropertyType.Trim();

		var listings = new List<Listing>
		{
			new("LST-1001", "412 Pine Ave", city, "WA", targetPrice * 0.98m, bedrooms, bathrooms, propertyType),
			new("LST-1002", "98 Cedar Ct", city, "WA", targetPrice * 1.02m, bedrooms, bathrooms + 1, propertyType),
			new("LST-1003", "760 Maple Dr", city, "WA", targetPrice * 0.94m, bedrooms + 1, bathrooms, propertyType)
		};

		var response = new AgentResponse(
			Name,
			$"Found {listings.Count} listings near {city}.",
			listings,
			Array.Empty<string>()
		);

		return Task.FromResult(response);
	}
}
