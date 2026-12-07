namespace EnergyReport.Messaging;

public interface IEventDispatcher
{
    Task DispatchAsync(string envelopeJson, CancellationToken ct = default);
}
