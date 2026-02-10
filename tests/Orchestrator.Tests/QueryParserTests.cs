namespace Orchestrator.Tests;

public sealed class QueryParserTests
{
    [Fact]
    public void Parse_ExtractsCommonFields()
    {
        var parsed = Orchestrator.QueryParser.Parse("Find a 2-bed condo under 800k in Seattle");

        Assert.Equal("Seattle", parsed.Location);
        Assert.Equal(800_000m, parsed.MaxBudget);
        Assert.Equal(2, parsed.Bedrooms);
        Assert.Equal("Condo", parsed.PropertyType);
    }
}
