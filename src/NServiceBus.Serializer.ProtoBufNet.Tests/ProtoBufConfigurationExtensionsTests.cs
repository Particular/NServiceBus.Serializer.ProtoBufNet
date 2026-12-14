namespace NServiceBus.Serializer.ProtoBufNet.Tests;

using Configuration.AdvancedExtensibility;
using NUnit.Framework;
using ProtoBuf.Meta;

[TestFixture]
public class ProtoBufConfigurationExtensionsTests
{
    [Test]
    public void Should_store_settings_for_the_serializer()
    {
        var model = RuntimeTypeModel.Create();
        var serialization = new EndpointConfiguration("Test").UseSerialization<ProtoBufSerializer>();

        serialization.ContentTypeKey("custom-key");
        serialization.RuntimeTypeModel(model);

        // The serializer receives these settings in SerializationDefinition.Configure
        var settings = serialization.GetSettings();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.GetContentTypeKey(), Is.EqualTo("custom-key"));
            Assert.That(settings.GetRuntimeTypeModel(), Is.SameAs(model));
        }
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    public void Should_reject_empty_content_type_key(string? contentTypeKey)
    {
        var serialization = new EndpointConfiguration("Test").UseSerialization<ProtoBufSerializer>();

        Assert.Catch<ArgumentException>(() => serialization.ContentTypeKey(contentTypeKey!));
    }

    [Test]
    public void Should_reject_null_runtime_type_model()
    {
        var serialization = new EndpointConfiguration("Test").UseSerialization<ProtoBufSerializer>();

        Assert.Throws<ArgumentNullException>(() => serialization.RuntimeTypeModel(null!));
    }
}