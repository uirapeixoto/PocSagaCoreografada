using System.Text;
using KafkaFlow;

namespace Shared.Messaging.Producing;

/// <summary>
/// The outbox already stores the fully-serialized event envelope as a JSON string
/// (written once, at the same moment as the business effect, per the Outbox pattern —
/// see docs/SDD.md §5). This serializer is a pass-through: it writes those UTF-8 bytes
/// as-is instead of re-serializing the string (which would wrap it in quotes).
/// </summary>
public sealed class RawJsonSerializer : ISerializer, IDeserializer
{
    public Task SerializeAsync(object message, Stream output, ISerializerContext context)
    {
        var json = (string)message;
        var bytes = Encoding.UTF8.GetBytes(json);
        return output.WriteAsync(bytes, 0, bytes.Length);
    }

    public async Task<object> DeserializeAsync(Stream input, Type type, ISerializerContext context)
    {
        using var reader = new StreamReader(input, Encoding.UTF8);
        return await reader.ReadToEndAsync();
    }
}
