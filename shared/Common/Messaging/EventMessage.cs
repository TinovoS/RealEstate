using System.Text.Json;

namespace RealEstate.Common.Messaging;

/// <summary>An event as JSON in a queue.</summary>
internal sealed class EventMessage
{
    /// <summary>Class name of the event.</summary>
    public required string Type { get; init; }

    /// <summary>The event itself.</summary>
    public required JsonElement Data { get; init; }
}
