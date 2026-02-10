using Contracts;

namespace Orchestrator;

public interface IBrokerOrchestrator
{
	Task<BrokerResponse> HandleAsync(BrokerRequest request, CancellationToken cancellationToken);
}
