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
}
