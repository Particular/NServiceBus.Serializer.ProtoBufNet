namespace NServiceBus.ProtoBuf;

using Configuration.AdvancedExtensibility;
using global::ProtoBuf.Meta;
using Serialization;
using Settings;

/// <summary>
/// Extensions for <see cref="SerializationExtensions{T}"/> to manipulate how messages are serialized via ProtoBuf.
/// </summary>
public static class ProtoBufConfigurationExtensions
{
    /// <summary>
    /// Configures the <see cref="RuntimeTypeModel"/> to use.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="RuntimeTypeModel.Default"/>.
    /// </remarks>
    /// <param name="config">The <see cref="SerializationExtensions{T}"/> instance.</param>
    /// <param name="runtimeTypeModel">The <see cref="RuntimeTypeModel"/> to use.</param>
    public static void RuntimeTypeModel(this SerializationExtensions<ProtoBufSerializer> config, RuntimeTypeModel runtimeTypeModel)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(runtimeTypeModel);

        config.GetSettings().Set(runtimeTypeModel);
    }

    internal static RuntimeTypeModel? GetRuntimeTypeModel(this IReadOnlySettings settings) =>
        settings.GetOrDefault<RuntimeTypeModel>();

    /// <summary>
    /// Configures the string to use for <see cref="Headers.ContentType"/> headers.
    /// </summary>
    /// <remarks>
    /// Defaults to "protobuf".
    /// </remarks>
    /// <param name="config">The <see cref="SerializationExtensions{T}"/> instance.</param>
    /// <param name="contentTypeKey">The content type key to use.</param>
    public static void ContentTypeKey(this SerializationExtensions<ProtoBufSerializer> config, string contentTypeKey)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentTypeKey);

        config.GetSettings().Set(ContentTypeKeySettingsKey, contentTypeKey);
    }

    internal static string? GetContentTypeKey(this IReadOnlySettings settings) =>
        settings.GetOrDefault<string>(ContentTypeKeySettingsKey);

    const string ContentTypeKeySettingsKey = "NServiceBus.ProtoBuf.ContentTypeKey";
}
