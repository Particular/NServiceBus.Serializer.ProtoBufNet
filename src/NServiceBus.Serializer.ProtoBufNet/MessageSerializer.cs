namespace NServiceBus.Serializer.ProtoBufNet;

using ProtoBuf.Meta;
using Serialization;

class MessageSerializer(string? contentType, RuntimeTypeModel? runtimeTypeModel) : IMessageSerializer
{
    public string ContentType { get; } = contentType ?? DefaultContentType;

    // Protobuf writes a message whose fields all have default values as zero bytes, so an empty body is a valid message.
    // Virtual so the runtime maps it to IMessageSerializer.SupportsZeroLengthMessages on Core versions that declare it.
    public virtual bool SupportsZeroLengthMessages => true;

    public void Serialize(object message, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(stream);

        // NServiceBus generates proxy types named "<Interface>__impl" for interface-based messages
        if (message.GetType().Name.EndsWith("__impl", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Interface based messages are not supported. Create a class that implements the desired interface.");
        }

        model.Serialize(stream, message);
    }

    public object[] Deserialize(ReadOnlyMemory<byte> body, IList<Type>? messageTypes = null)
    {
        if (messageTypes is null || messageTypes.Count == 0)
        {
            throw new InvalidOperationException($"The ProtoBuf serializer requires the message type to be known. Ensure the '{Headers.EnclosedMessageTypes}' header contains a type that can be resolved.");
        }

        return [model.Deserialize(messageTypes[0], body)];
    }

    readonly RuntimeTypeModel model = runtimeTypeModel ?? RuntimeTypeModel.Default;

    public const string DefaultContentType = "protobuf";
}