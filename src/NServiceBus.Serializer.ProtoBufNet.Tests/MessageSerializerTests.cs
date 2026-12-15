namespace NServiceBus.Serializer.ProtoBufNet.Tests;

using NUnit.Framework;
using ProtoBuf;
using ProtoBuf.Meta;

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

    [Test]
    public void Should_support_zero_length_messages()
    {
        // Core reads the flag through IMessageSerializer, which declares it from 10.3. The runtime maps only a virtual
        // member to it, so a non-virtual property compiled against an older Core would leave the default false.
        var serializer = new MessageSerializer(null, null);
        var getter = typeof(MessageSerializer).GetProperty(nameof(MessageSerializer.SupportsZeroLengthMessages))!.GetMethod!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(serializer.SupportsZeroLengthMessages, Is.True);
            Assert.That(getter.IsVirtual, Is.True);
        }
    }

    [Test]
    public void Should_write_message_with_default_values_as_zero_bytes()
    {
        var serializer = new MessageSerializer(null, null);
        using var stream = new MemoryStream();

        serializer.Serialize(new OrderCancelled(), stream);

        Assert.That(stream.Length, Is.Zero);
    }

    [Test]
    public void Should_read_zero_bytes_as_message_with_default_values()
    {
        var serializer = new MessageSerializer(null, null);

        var result = serializer.Deserialize(ReadOnlyMemory<byte>.Empty, [typeof(OrderCancelled)]);

        var message = (OrderCancelled)result.Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(message.OrderId, Is.Null);
            Assert.That(message.Quantity, Is.Zero);
        }
    }

    [Test]
    public void Should_read_google_protobuf_timestamp_into_level300_contract()
    {
        var serializer = new MessageSerializer(null, null);

        var result = serializer.Deserialize(OrderCreatedFromGoogleProtobuf(), [typeof(OrderCreated)]);

        var message = (OrderCreated)result.Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(message.OrderId, Is.EqualTo("order-1"));
            Assert.That(message.Quantity, Is.EqualTo(2));
            Assert.That(message.CreatedAt, Is.EqualTo(CreatedAt));
            Assert.That(message.CreatedAt.Kind, Is.EqualTo(DateTimeKind.Utc));
        }
    }

    [Test]
    public void Should_not_read_google_protobuf_timestamp_into_default_level_contract()
    {
        var serializer = new MessageSerializer(null, null);

        DateTime? createdAt;
        try
        {
            var result = serializer.Deserialize(OrderCreatedFromGoogleProtobuf(), [typeof(OrderCreatedWithDefaultLevel)]);
            createdAt = ((OrderCreatedWithDefaultLevel)result.Single()).CreatedAt;
        }
        catch (Exception)
        {
            // Depending on the value, the default level either throws or reads a different date.
            createdAt = null;
        }

        Assert.That(createdAt, Is.Not.EqualTo(CreatedAt));
    }

    // Writes the payload with Google.Protobuf, the way a sender on another platform produces it from this schema:
    // message OrderCreated { string order_id = 1; int32 quantity = 2; google.protobuf.Timestamp created_at = 3; }
    static byte[] OrderCreatedFromGoogleProtobuf()
    {
        using var buffer = new MemoryStream();
        var output = new Google.Protobuf.CodedOutputStream(buffer);
        output.WriteTag(1, Google.Protobuf.WireFormat.WireType.LengthDelimited);
        output.WriteString("order-1");
        output.WriteTag(2, Google.Protobuf.WireFormat.WireType.Varint);
        output.WriteInt32(2);
        output.WriteTag(3, Google.Protobuf.WireFormat.WireType.LengthDelimited);
        output.WriteBytes(Google.Protobuf.MessageExtensions.ToByteString(Google.Protobuf.WellKnownTypes.Timestamp.FromDateTime(CreatedAt)));
        output.Flush();
        return buffer.ToArray();
    }

    static readonly DateTime CreatedAt = new DateTime(2026, 12, 3, 9, 30, 15, DateTimeKind.Utc).AddTicks(1_234_567);

    static SampleMessage RoundTrip(MessageSerializer serializer, SampleMessage message)
    {
        using var stream = new MemoryStream();
        serializer.Serialize(message, stream);

        var result = serializer.Deserialize(stream.ToArray(), [typeof(SampleMessage)]);

        Assert.That(result, Has.Length.EqualTo(1));
        return (SampleMessage)result[0];
    }

    // Protobuf writes no bytes for a null string or a zero int. A DateTime field is always written, even with a default value.
    [ProtoContract]
    public class OrderCancelled : IMessage
    {
        [ProtoMember(1)]
        public string? OrderId { get; set; }

        [ProtoMember(2)]
        public int Quantity { get; set; }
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

    // Level240 and higher read DateTime as google.protobuf.Timestamp.
    [ProtoContract]
    [CompatibilityLevel(CompatibilityLevel.Level300)]
    public class OrderCreated : IMessage
    {
        [ProtoMember(1)]
        public string? OrderId { get; set; }

        [ProtoMember(2)]
        public int Quantity { get; set; }

        [ProtoMember(3)]
        public DateTime CreatedAt { get; set; }
    }

    // The default level reads DateTime in protobuf-net's own bcl.DateTime format.
    [ProtoContract]
    public class OrderCreatedWithDefaultLevel : IMessage
    {
        [ProtoMember(1)]
        public string? OrderId { get; set; }

        [ProtoMember(2)]
        public int Quantity { get; set; }

        [ProtoMember(3)]
        public DateTime CreatedAt { get; set; }
    }

    // Matches the naming of the proxy types NServiceBus generates for interface-based messages
    class InterfaceMessage__impl;
}