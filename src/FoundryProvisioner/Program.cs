using Azure.AI.Projects;
using Azure.AI.Agents.Persistent;
using Azure.Identity;

static string RequiredEnv(string name)
{
	return Environment.GetEnvironmentVariable(name)
		?? throw new InvalidOperationException($"Missing required environment variable: {name}");
}

var projectEndpoint = RequiredEnv("PROJECT_ENDPOINT");
var modelDeploymentName = RequiredEnv("MODEL_DEPLOYMENT_NAME");

var projectClient = new AIProjectClient(new Uri(projectEndpoint), new DefaultAzureCredential());
var agents = projectClient.GetPersistentAgentsClient();

Console.WriteLine("Provisioning Azure AI Foundry Persistent Agents...");
Console.WriteLine($"PROJECT_ENDPOINT={projectEndpoint}");
Console.WriteLine($"MODEL_DEPLOYMENT_NAME={modelDeploymentName}");
Console.WriteLine();

var listingsTask = CreateAgentAsync(
	agents,
	modelDeploymentName,
	name: "RealEstateBroker-ListingsAgent",
	instructions: ListingsInstructions());

var pricingTask = CreateAgentAsync(
	agents,
	modelDeploymentName,
	name: "RealEstateBroker-PricingAgent",
	instructions: PricingInstructions());

var complianceTask = CreateAgentAsync(
	agents,
	modelDeploymentName,
	name: "RealEstateBroker-ComplianceAgent",
	instructions: ComplianceInstructions());

await Task.WhenAll(listingsTask, pricingTask, complianceTask);

Console.WriteLine("Created agents:");
Console.WriteLine($"LISTINGS_AGENT_ID={listingsTask.Result.Id}");
Console.WriteLine($"PRICING_AGENT_ID={pricingTask.Result.Id}");
Console.WriteLine($"COMPLIANCE_AGENT_ID={complianceTask.Result.Id}");
Console.WriteLine();

Console.WriteLine("Next: set these environment variables for the API/Orchestrator:");
Console.WriteLine($"PROJECT_ENDPOINT={projectEndpoint}");
Console.WriteLine($"LISTINGS_AGENT_ID={listingsTask.Result.Id}");
Console.WriteLine($"PRICING_AGENT_ID={pricingTask.Result.Id}");
Console.WriteLine($"COMPLIANCE_AGENT_ID={complianceTask.Result.Id}");

static async Task<PersistentAgent> CreateAgentAsync(
	PersistentAgentsClient agents,
	string modelDeploymentName,
	string name,
	string instructions)
{
	Console.WriteLine($"Creating agent: {name}");
	var response = await agents.Administration.CreateAgentAsync(
		model: modelDeploymentName,
		name: name,
		instructions: instructions);
	return response.Value;
}

static string ListingsInstructions()
{
	return """
You are the Listings specialist for a real-estate broker assistant.

TASK
- Given a buyer request (as JSON), return candidate listings.

OUTPUT RULES (STRICT)
- Return ONLY valid JSON.
- No markdown, no code fences, no commentary.
- Output MUST be a JSON array of Listing objects.

SCHEMA
[
  {
    "listingId": "string",
    "address": "string",
    "city": "string",
    "state": "string",
    "price": 123456,
    "bedrooms": 3,
    "bathrooms": 2,
    "propertyType": "Single Family|Townhouse|Condo|..."
  }
]

GUIDANCE
- Prefer listings matching the buyer criteria.
- If data is missing, still return reasonable options but keep them consistent with the request.
""";
}

static string PricingInstructions()
{
	return """
You are the Pricing specialist for a real-estate broker assistant.

TASK
- Given a buyer request (as JSON), estimate a plausible price range and explain briefly.

OUTPUT RULES (STRICT)
- Return ONLY valid JSON.
- No markdown, no code fences, no commentary.
- Output MUST be a single PricingGuidance object.

SCHEMA
{
  "estimatedLow": 900000,
  "estimatedHigh": 1100000,
  "rationale": "short explanation",
  "confidence": "Low|Medium|High"
}
""";
}

static string ComplianceInstructions()
{
	return """
You are the Compliance specialist for a real-estate broker assistant.

TASK
- Given a buyer request (as JSON), return important compliance/disclosure reminders.

OUTPUT RULES (STRICT)
- Return ONLY valid JSON.
- No markdown, no code fences, no commentary.
- Output MUST be a JSON array of ComplianceNotice objects.

SCHEMA
[
  {
    "title": "string",
    "detail": "string",
    "severity": "Low|Medium|High"
  }
]

GUIDANCE
- Always include a Fair Housing / anti-steering reminder (High severity).
""";
}
