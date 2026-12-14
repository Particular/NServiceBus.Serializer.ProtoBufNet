namespace NServiceBus.Serializer.ProtoBufNet.AcceptanceTests;

using AcceptanceTesting;
using NUnit.Framework;
using ProtoBuf;

public class When_sending_a_message
{
    [Test]
    public async Task Should_deserialize_message_with_protobuf()
    {
        var context = await Scenario.Define<Context>()
            .WithEndpoint<Endpoint>(endpoint => endpoint.When(session => session.SendLocal(new MessageToSend { Property = "PropertyValue" })))
            .Done(c => c.MessageReceived)
            .Run();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.ReceivedProperty, Is.EqualTo("PropertyValue"));
            Assert.That(context.ContentType, Is.EqualTo("protobuf"));
        }
    }

    public class Context : ScenarioContext
    {
        public bool MessageReceived { get; set; }
        public string? ReceivedProperty { get; set; }
        public string? ContentType { get; set; }
    }

    public class Endpoint : EndpointConfigurationBuilder
    {
        public Endpoint() => EndpointSetup<DefaultServer>();

        public class MessageHandler(Context testContext) : IHandleMessages<MessageToSend>
        {
            public Task Handle(MessageToSend message, IMessageHandlerContext context)
            {
                testContext.ReceivedProperty = message.Property;
                testContext.ContentType = context.MessageHeaders[Headers.ContentType];
                testContext.MessageReceived = true;
                return Task.CompletedTask;
            }
        }
    }

    [ProtoContract]
    public class MessageToSend : IMessage
    {
        [ProtoMember(1)]
        public string? Property { get; set; }
    }
}