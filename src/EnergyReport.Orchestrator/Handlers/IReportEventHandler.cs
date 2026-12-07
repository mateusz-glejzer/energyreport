using System.Text.Json;
using EnergyReport.Contracts;

namespace EnergyReport.Orchestrator.Handlers;

public interface IReportEventHandler
{
    string EventType { get; }

    Task HandleAsync(EventMetadata metadata, JsonElement payload, CancellationToken ct);
}
