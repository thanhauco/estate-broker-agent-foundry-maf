using ComplianceAgent;
using Contracts;
using ListingsAgent;
using PricingAgent;

namespace Orchestrator.Tests;

public sealed class BrokerOrchestratorTests
{
    [Fact]
    public async Task HandleAsync_ReturnsListingsPricingAndCompliance()
    {
        var request = new BrokerRequest(
            Query: "Find a 3-bed under $1.2M in Bellevue",
            Location: "Bellevue",
            MaxBudget: 1_200_000m,
            Bedrooms: 3,
            Bathrooms: 2,
            PropertyType: "Single Family",
            MustHaves: new List<string> { "Garage" }
        );

        var orchestrator = new Orchestrator.BrokerOrchestrator(
            new IAgent[]
            {
                new ListingsAgent.ListingsAgent(),
                new PricingAgent.PricingAgent(),
                new ComplianceAgent.ComplianceAgent()
            },
            new Orchestrator.OrchestratorLogger(verbose: false)
        );

        var response = await orchestrator.HandleAsync(request, CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(3, response.Listings.Count);
        Assert.NotNull(response.Pricing);
        Assert.True(response.ComplianceNotes.Count >= 2);
        Assert.Empty(response.MissingData);
        Assert.Contains("Listings:", response.Summary);
    }
}
