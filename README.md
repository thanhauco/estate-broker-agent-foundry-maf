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
Implementation in progress.

## Run
From the repository root:

```bash
dotnet run --project src/Orchestrator/Orchestrator.csproj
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
