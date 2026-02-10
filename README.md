# Real-Estate Broker (Microsoft Foundry + Microsoft Agent Framework)

This project is a C# solution that demonstrates a multi-agent orchestration flow for a real-estate broker experience. The orchestrator coordinates three agents: Listings, Pricing, and Compliance.

## Analysis
- Goal: Provide a broker-like response that combines listings, pricing guidance, and compliance notes.
- Primary capabilities: intake user request, coordinate agents, return a consolidated response.
- Key risks: inconsistent agent outputs, insufficient grounding for pricing, missing compliance rules, and lack of orchestration guardrails.
- Non-goals (v1): advanced MLS integrations, full legal opinion automation, or production-grade policy enforcement.

## Architecture Overview

![Architecture Overview](docs/diagrams/architecture-overview.png)

![Component Diagram](docs/diagrams/component-diagram.png)

![Sequence Diagram](docs/diagrams/sequence-diagram.png)

## Orchestrator Deep Dive

### Responsibilities
- Parse user intent into a structured request.
- Decide which agents to invoke and in what order.
- Run agents in parallel with timeouts and retries.
- Normalize agent outputs into a single response.
- Apply policy/guardrails for missing data or compliance warnings.

### Core Flow
1. Input normalization: extract location, budget, property type, bedrooms, and constraints.
2. Planning and routing: select agents and create per-agent requests.
3. Execution: dispatch calls in parallel and capture results.
4. Synthesis: merge listings, pricing, and compliance outputs.
5. Policy checks: append required warnings or disclaimers.
6. Output formatting: return structured data plus a human-friendly summary.

### Modules
- Request Parser: converts user text into `BrokerRequest`.
- Planner: builds the orchestration plan.
- Agent Runner: executes agents with tracing and retries.
- Synthesis Engine: resolves conflicts and ranks results.
- Policy Gate: appends compliance notes and flags uncertainties.

### Error Handling
- If an agent fails, continue and annotate missing sections.
- If pricing conflicts with listings, prefer listing facts and explain variance.
- If compliance flags exist, elevate them in the final response.

## Status
Working end-to-end locally. Supports both:
- local stub agents (default)
- real Azure AI Foundry Persistent Agents (MAF) when configured via environment variables

## Run
From the repository root:

```bash
dotnet run --project src/Orchestrator/Orchestrator.csproj
```

## Use Azure AI Foundry Agents (real MAF)

If the following environment variables are set, the console and HTTP API will call your **Azure AI Foundry Persistent Agents** (instead of the local stub agents):

- `PROJECT_ENDPOINT`
- `LISTINGS_AGENT_ID`
- `PRICING_AGENT_ID`
- `COMPLIANCE_AGENT_ID`

Authentication uses `DefaultAzureCredential` (for local dev this typically means `az login`; for CI/hosted runs use Managed Identity or `AZURE_TENANT_ID`/`AZURE_CLIENT_ID`/`AZURE_CLIENT_SECRET`).

### Provision the 3 agents (Listings/Pricing/Compliance)

This repo includes a provisioning tool that creates the three **Azure AI Foundry Persistent Agents** and prints their IDs:

```bash
dotnet run --project src/FoundryProvisioner/FoundryProvisioner.csproj
```

Required environment variables for provisioning:
- `PROJECT_ENDPOINT`
- `MODEL_DEPLOYMENT_NAME`

The tool outputs:
- `LISTINGS_AGENT_ID`
- `PRICING_AGENT_ID`
- `COMPLIANCE_AGENT_ID`

## Run the HTTP API (deployable)

```bash
dotnet run --project src/Api/Api.csproj
```

Endpoints:
- `GET /health`
- `POST /broker`

Example:

```bash
curl -s http://localhost:5000/health
curl -s -X POST http://localhost:5000/broker -H "Content-Type: application/json" -d '{"query":"Find a 2-bed condo under 800k in Seattle"}'
```

## Verbose Run (shows orchestration steps)

```bash
dotnet run --project src/Orchestrator/Orchestrator.csproj -- --verbose
```

You can also pass simple request parameters:

```bash
dotnet run --project src/Orchestrator/Orchestrator.csproj -- -v --location Bellevue --maxBudget 1200000 --bedrooms 3 --bathrooms 2 --propertyType "Single Family" --mustHave Garage --mustHave "Updated Kitchen"
```

## Debug Steps (VS Code)
- Set breakpoints in `BrokerOrchestrator.HandleAsync` and each agent `HandleAsync`.
- Run verbose mode to see timing and agent summaries printed while debugging.
- Use the correlation id printed in verbose mode to match logs across agents.

## Collaboration Steps
- Edit diagrams in `docs/diagrams/*.mmd`, then regenerate PNGs (see docs/diagrams/README.md).
- Add/extend unit tests and run:

```bash
dotnet test
```

## Deploy + Test in Azure (for Azure AI Foundry integration)

Azure AI Foundry typically integrates with hosted endpoints/tools. This repo includes a deployable HTTP API (`src/Api`) plus a GitHub Actions pipeline that can:
- run `dotnet test`
- build and push a container image
- deploy to Azure Container Apps
- run a basic smoke test (`/health` and `/broker`)

### GitHub Actions workflow
Workflow file: `.github/workflows/ci-cd.yml`

Required GitHub Secrets:
- `AZURE_CLIENT_ID`
- `AZURE_TENANT_ID`
- `AZURE_SUBSCRIPTION_ID`
- `AZURE_RESOURCE_GROUP`
- `AZURE_LOCATION` (example: `westus2`)
- `ACR_NAME` (globally-unique registry name, no dots)
- `CONTAINERAPPS_ENV_NAME`
- `CONTAINERAPP_NAME`

Optional (enables the deployed API to use real Foundry agents):
- `FOUNDRY_PROJECT_ENDPOINT`
- `FOUNDRY_LISTINGS_AGENT_ID`
- `FOUNDRY_PRICING_AGENT_ID`
- `FOUNDRY_COMPLIANCE_AGENT_ID`

After deploy, the workflow prints the Container App FQDN. Use it as the base URL.

### Smoke test locally (against a deployed endpoint)

```powershell
./scripts/smoke-test.ps1 -BaseUrl "https://<your-fqdn>"
```

### Connect to Azure AI Foundry
Once deployed, use the API base URL (Container App FQDN) as the endpoint your Foundry project calls.

Exact UI steps can vary by Foundry project setup, but the common pattern is:
- create/open a Foundry Project
- add a custom tool/endpoint that calls `POST /broker`
- run a prompt-based evaluation set that hits your deployed endpoint
