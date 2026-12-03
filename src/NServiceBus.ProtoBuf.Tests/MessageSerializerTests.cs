namespace NServiceBus.ProtoBuf.Tests;

using global::ProtoBuf;
using global::ProtoBuf.Meta;
using NUnit.Framework;

[TestFixture]
public class MessageSerializerTests
{
    [Test]
    public void Should_round_trip_message()
    {
        var serializer = new MessageSerializer(null, null);
        var original = new SampleMessage { Name = "Value", Count = 42, Timestamp = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc) };

        var result = RoundTrip(serializer, original);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Name, Is.EqualTo(original.Name));
            Assert.That(result.Count, Is.EqualTo(original.Count));
            Assert.That(result.Timestamp, Is.EqualTo(original.Timestamp));
        }
    }

    [Test]
    public void Should_use_protobuf_as_default_content_type() =>
        Assert.That(new MessageSerializer(null, null).ContentType, Is.EqualTo("protobuf"));

    [Test]
    public void Should_use_custom_content_type() =>
        Assert.That(new MessageSerializer("custom-key", null).ContentType, Is.EqualTo("custom-key"));

    [Test]
    public void Should_use_custom_runtime_type_model()
    {
        var model = RuntimeTypeModel.Create();
        model.IncludeDateTimeKind = true;
        var serializer = new MessageSerializer(null, model);
        var original = new SampleMessage { Timestamp = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Local) };

        var result = RoundTrip(serializer, original);

        Assert.That(result.Timestamp.Kind, Is.EqualTo(DateTimeKind.Local));
    }

    [Test]
    public void Should_throw_for_interface_based_messages()
    {
        var serializer = new MessageSerializer(null, null);
        using var stream = new MemoryStream();

        var exception = Assert.Throws<InvalidOperationException>(() => serializer.Serialize(new InterfaceMessage__impl(), stream));

        Assert.That(exception!.Message, Does.StartWith("Interface based messages are not supported."));
    }

    [Test]
    public void Should_throw_when_message_types_are_unknown()
    {
        var serializer = new MessageSerializer(null, null);

        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<InvalidOperationException>(() => serializer.Deserialize(ReadOnlyMemory<byte>.Empty));
            Assert.Throws<InvalidOperationException>(() => serializer.Deserialize(ReadOnlyMemory<byte>.Empty, []));
        }
    }

    static SampleMessage RoundTrip(MessageSerializer serializer, SampleMessage message)
    {
        using var stream = new MemoryStream();
        serializer.Serialize(message, stream);

        var result = serializer.Deserialize(stream.ToArray(), [typeof(SampleMessage)]);

        Assert.That(result, Has.Length.EqualTo(1));
        return (SampleMessage)result[0];
    }

    [ProtoContract]
    public class SampleMessage : IMessage
    {
        [ProtoMember(1)]
        public string? Name { get; set; }

        [ProtoMember(2)]
        public int Count { get; set; }

        [ProtoMember(3)]
        public DateTime Timestamp { get; set; }
    }

    // Matches the naming of the proxy types NServiceBus generates for interface-based messages
    class InterfaceMessage__impl;
}
