namespace NServiceBus.Serializer.ProtoBufNet.Tests;

using NUnit.Framework;
using ProtoBuf;

// Core passes the types from the NServiceBus.EnclosedMessageTypes header that the receiver resolves, concrete type
// first, and the serializer deserializes into the first one.
[TestFixture]
public class MessageInheritanceTests
{
    [Test]
    public void Should_read_base_members_when_base_declares_subtype()
    {
        var serializer = new MessageSerializer(null, null);

        var result = serializer.Deserialize(Serialize(serializer, new OrderPlaced { OrderId = "order-1", Quantity = 2 }), [typeof(OrderPlaced), typeof(OrderEvent)]);

        var message = (OrderPlaced)result.Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(message.OrderId, Is.EqualTo("order-1"));
            Assert.That(message.Quantity, Is.EqualTo(2));
        }
    }

    [Test]
    public void Should_read_subtype_when_receiver_resolves_only_base_type()
    {
        var serializer = new MessageSerializer(null, null);

        var result = serializer.Deserialize(Serialize(serializer, new OrderPlaced { OrderId = "order-1", Quantity = 2 }), [typeof(OrderEvent)]);

        var message = (OrderPlaced)result.Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(message.OrderId, Is.EqualTo("order-1"));
            Assert.That(message.Quantity, Is.EqualTo(2));
        }
    }

    [Test]
    public void Should_read_base_members_when_receiver_contract_does_not_declare_subtype()
    {
        var serializer = new MessageSerializer(null, null);

        var result = serializer.Deserialize(Serialize(serializer, new OrderPlaced { OrderId = "order-1", Quantity = 2 }), [typeof(OrderEventWithoutSubtypes)]);

        Assert.That(((OrderEventWithoutSubtypes)result.Single()).OrderId, Is.EqualTo("order-1"));
    }

    [Test]
    public void Should_lose_base_members_when_base_does_not_declare_subtype()
    {
        var serializer = new MessageSerializer(null, null);
        var body = Serialize(serializer, new UndeclaredOrderPlaced { OrderId = "order-1", Quantity = 2 });

        var asSubtype = (UndeclaredOrderPlaced)serializer.Deserialize(body, [typeof(UndeclaredOrderPlaced), typeof(UndeclaredOrderEvent)]).Single();
        var asBaseType = (UndeclaredOrderEvent)serializer.Deserialize(body, [typeof(UndeclaredOrderEvent)]).Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(asSubtype.Quantity, Is.EqualTo(2));
            Assert.That(asSubtype.OrderId, Is.Null, "protobuf-net writes base members only when the base type declares the subtype");
            Assert.That(asBaseType.OrderId, Is.Null);
        }
    }

    [Test]
    public void Should_throw_when_receiver_resolves_only_an_interface()
    {
        var serializer = new MessageSerializer(null, null);
        var body = Serialize(serializer, new OrderShipped { OrderId = "order-1" });

        Assert.Throws<InvalidOperationException>(() => serializer.Deserialize(body, [typeof(IOrderShipped)]));
    }

    static byte[] Serialize(MessageSerializer serializer, object message)
    {
        using var stream = new MemoryStream();
        serializer.Serialize(message, stream);
        return stream.ToArray();
    }

    [ProtoContract]
    [ProtoInclude(10, typeof(OrderPlaced))]
    public class OrderEvent : IEvent
    {
        [ProtoMember(1)]
        public string? OrderId { get; set; }
    }

    [ProtoContract]
    public class OrderPlaced : OrderEvent
    {
        [ProtoMember(2)]
        public int Quantity { get; set; }
    }

    // An older version of OrderEvent, from before OrderPlaced was added
    [ProtoContract]
    public class OrderEventWithoutSubtypes : IEvent
    {
        [ProtoMember(1)]
        public string? OrderId { get; set; }
    }

    [ProtoContract]
    public class UndeclaredOrderEvent : IEvent
    {
        [ProtoMember(1)]
        public string? OrderId { get; set; }
    }

    // protobuf-net's analyzer flags the missing [ProtoInclude]; consumers who do not reference protobuf-net directly do not get the analyzer
#pragma warning disable PBN0013
    [ProtoContract]
    public class UndeclaredOrderPlaced : UndeclaredOrderEvent
#pragma warning restore PBN0013
    {
        [ProtoMember(2)]
        public int Quantity { get; set; }
    }

    public interface IOrderShipped : IEvent
    {
        string? OrderId { get; set; }
    }

    [ProtoContract]
    public class OrderShipped : IOrderShipped
    {
        [ProtoMember(1)]
        public string? OrderId { get; set; }
    }
}