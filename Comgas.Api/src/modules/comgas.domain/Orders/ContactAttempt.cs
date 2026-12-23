using System.Text.Json;
using System.Text.Json.Serialization;

namespace Comgas.Domain.Orders;

/// <summary>Un intento de hablar con el titular. Se guarda como datos del evento del pedido.</summary>
public sealed record ContactAttempt(ContactChannel Channel, ContactResult Result)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static ContactAttempt Parse(string eventData) => JsonSerializer.Deserialize<ContactAttempt>(eventData, Options)!;

    public string ToEventData() => JsonSerializer.Serialize(this, Options);
}
