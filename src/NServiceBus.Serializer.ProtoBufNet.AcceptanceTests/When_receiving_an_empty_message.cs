namespace NServiceBus.Serializer.ProtoBufNet.AcceptanceTests;

using AcceptanceTesting;
using NUnit.Framework;
using ProtoBuf;

// Protobuf writes a message whose fields all have default values as zero bytes. The serializer tells Core it supports
// zero-length messages, so Core passes the empty body to it instead of skipping the message.
// See https://github.com/Particular/NServiceBus/issues/7401.
public class When_receiving_an_empty_message
{
    [Test]
    public async Task Should_invoke_the_handler()
    {
        var context = await Scenario.Define<Context>()
            .WithEndpoint<Endpoint>(endpoint => endpoint.When(session => session.SendLocal(new EmptyMessage())))
            .Done(c => c.ReceivePipelineCompleted)
            .Run();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.BodyLength, Is.Zero, "protobuf writes a message without fields as zero bytes");
            Assert.That(context.Handled, Is.True, "the serializer supports zero-length messages");
        }
    }

    public class Context : ScenarioContext
    {
        public bool ReceivePipelineCompleted { get; set; }
        public int BodyLength { get; set; } = -1;
        public bool Handled { get; set; }
    }

    public class Endpoint : EndpointConfigurationBuilder
    {
        public Endpoint() =>
            EndpointSetup<DefaultServer, Context>((configuration, context) =>
                configuration.Pipeline.OnReceivePipelineCompleted((completed, _) =>
                {
                    context.BodyLength = completed.ProcessedMessage.Body.Length;
                    context.ReceivePipelineCompleted = true;
                    return Task.CompletedTask;
                }));

        public class MessageHandler(Context testContext) : IHandleMessages<EmptyMessage>
        {
            public Task Handle(EmptyMessage message, IMessageHandlerContext context)
            {
                testContext.Handled = true;
                return Task.CompletedTask;
            }
        }
    }

    [ProtoContract]
    public class EmptyMessage : IMessage;
}