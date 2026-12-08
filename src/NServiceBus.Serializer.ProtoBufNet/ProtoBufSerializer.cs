namespace NServiceBus;

using MessageInterfaces;
using Serialization;
using Serializer.ProtoBufNet;
using Settings;

/// <summary>
/// Defines the capabilities of the ProtoBuf serializer.
/// </summary>
public class ProtoBufSerializer : SerializationDefinition
{
    /// <summary>
    /// <see cref="SerializationDefinition.Configure"/>.
    /// </summary>
    public override Func<IMessageMapper, IMessageSerializer> Configure(IReadOnlySettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return _ => new MessageSerializer(settings.GetContentTypeKey(), settings.GetRuntimeTypeModel());
    }

    /// <summary>
    /// Protobuf writes a message whose fields all have default values as zero bytes, so an empty body is a valid message.
    /// </summary>
    public override bool SupportsZeroLengthMessages => true;
}
