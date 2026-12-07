namespace NServiceBus.ProtoBuf.AcceptanceTests.CloudEvents;

using System.Text.Json;
using AcceptanceTesting;
using Envelope.CloudEvents;
using global::ProtoBuf;
using NUnit.Framework;

// A non-.NET system publishes a protobuf payload in a CloudEvent, and an endpoint with ProtoBuf as its main serializer
// receives it, as in the CloudEvents samples. As the main serializer, ProtoBuf deserializes every message, so the tests
// do not depend on the transport setting NServiceBus.ContentType.
public class When_receiving_a_cloud_event
{
    [Test]
    public async Task Should_deserialize_binary_content_mode()
    {
        var context = await Run<BinaryCloudEventEndpoint>();

        AssertHandled(context);
        Assert.That(context.MessageId, Is.EqualTo(context.CloudEventId), "The message ID should come from ce-id");
    }

    [Test]
    public async Task Should_deserialize_structured_content_mode()
    {
        var context = await Run<StructuredCloudEventEndpoint>();

        AssertHandled(context);
    }

    static Task<Context> Run<TEndpoint>() where TEndpoint : EndpointConfigurationBuilder, new() =>
        Scenario.Define<Context>()
            .WithEndpoint<TEndpoint>(endpoint => endpoint
                .DoNotFailOnErrorMessages()
                .When(session => NativeCloudEvent.SendLocal(session, new OrderCreated())))
            .Done(c => c.Handled || c.Failure is not null)
            .Run();

    static void AssertHandled(Context context)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.Failure, Is.Null);
            Assert.That(context.Handled, Is.True);
            Assert.That(context.Message!.OrderId, Is.EqualTo("order-1"));
            Assert.That(context.Message.Quantity, Is.EqualTo(2));
            Assert.That(context.Message.CreatedAt, Is.EqualTo(CreatedAt));
            // Core sets NServiceBus.ContentType to the content type of the serializer that deserialized the message.
            Assert.That(context.ContentType, Is.EqualTo(ProtoBufSerializerContentType));
        }
    }

    // Binary content mode: the attributes as ce-* headers and the protobuf payload as the body.
    static NativeCloudEvent BinaryCloudEvent() =>
        new(messageId => new Dictionary<string, string>
        {
            ["ce-specversion"] = "1.0",
            ["ce-type"] = CloudEventType,
            ["ce-source"] = "/orders",
            ["ce-id"] = messageId,
            ["ce-time"] = "2026-12-03T10:00:00Z",
            ["content-type"] = "application/protobuf"
        }, NativeCloudEvent.OrderCreatedFromForeignSender("order-1", 2, CreatedAt));

    // Structured content mode: the whole event as JSON, with the protobuf payload base64-encoded in data_base64.
    static NativeCloudEvent StructuredCloudEvent() =>
        new(_ => new Dictionary<string, string>
        {
            [Headers.ContentType] = "application/cloudevents+json; charset=utf-8"
        }, JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, string>
        {
            ["specversion"] = "1.0",
            ["type"] = CloudEventType,
            ["source"] = "/orders",
            ["id"] = "c7d1e2a4-6f3b-4a8e-9b1d-0e5f2a7c9d31",
            ["time"] = "2026-12-03T10:00:00Z",
            ["datacontenttype"] = "application/protobuf",
            ["data_base64"] = Convert.ToBase64String(NativeCloudEvent.OrderCreatedFromForeignSender("order-1", 2, CreatedAt))
        }));

    static void Configure(EndpointConfiguration configuration, Context context, NativeCloudEvent cloudEvent)
    {
        // DefaultServer already uses ProtoBuf as the main serializer.
        configuration.EnableCloudEvents().TypeMappings[CloudEventType] = [typeof(OrderCreated)];
        configuration.Recoverability().Failed(failed => failed.OnMessageSentToErrorQueue((message, _) =>
        {
            context.Failure = message.Exception;
            return Task.CompletedTask;
        }));
        cloudEvent.RegisterIn(configuration);
    }

    const string CloudEventType = "com.example.order.created";
    const string ProtoBufSerializerContentType = "protobuf";
    static readonly DateTime CreatedAt = new(2026, 12, 3, 9, 30, 15, DateTimeKind.Utc);

    public class Context : ScenarioContext
    {
        public bool Handled { get; set; }
        public OrderCreated? Message { get; set; }
        public string? MessageId { get; set; }
        public string? CloudEventId { get; set; }
        public string? ContentType { get; set; }
        public Exception? Failure { get; set; }
    }

    public class BinaryCloudEventEndpoint : EndpointConfigurationBuilder
    {
        public BinaryCloudEventEndpoint() =>
            EndpointSetup<DefaultServer, Context>((configuration, context) => Configure(configuration, context, BinaryCloudEvent()));

        public class Handler(Context testContext) : IHandleMessages<OrderCreated>
        {
            public Task Handle(OrderCreated message, IMessageHandlerContext context) => Record(testContext, message, context);
        }
    }

    public class StructuredCloudEventEndpoint : EndpointConfigurationBuilder
    {
        public StructuredCloudEventEndpoint() =>
            EndpointSetup<DefaultServer, Context>((configuration, context) => Configure(configuration, context, StructuredCloudEvent()));

        public class Handler(Context testContext) : IHandleMessages<OrderCreated>
        {
            public Task Handle(OrderCreated message, IMessageHandlerContext context) => Record(testContext, message, context);
        }
    }

    static Task Record(Context testContext, OrderCreated message, IMessageHandlerContext context)
    {
        testContext.Message = message;
        testContext.MessageId = context.MessageId;
        testContext.CloudEventId = context.MessageHeaders.GetValueOrDefault("ce-id");
        testContext.ContentType = context.MessageHeaders[Headers.ContentType];
        testContext.Handled = true;
        return Task.CompletedTask;
    }

    // The receiver's contract for the foreign schema. Level300 reads created_at as google.protobuf.Timestamp.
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
}
