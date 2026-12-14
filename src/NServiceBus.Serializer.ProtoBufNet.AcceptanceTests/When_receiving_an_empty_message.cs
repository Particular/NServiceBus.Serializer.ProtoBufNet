namespace NServiceBus.Serializer.ProtoBufNet.AcceptanceTests;

using AcceptanceTesting;
using NUnit.Framework;
using ProtoBuf;

// Protobuf writes nothing for a message without fields, so the body is zero bytes. Core skips deserialization for a
// zero-length body, before it calls the serializer, so no handler runs. The message is still consumed without an error.
// This test records that behavior. See https://github.com/Particular/NServiceBus/issues/7401.
public class When_receiving_an_empty_message
{
    [Test]
    public async Task Should_not_invoke_the_handler()
    {
        // Wait for the receive pipeline to complete, because the handler never runs.
        var context = await Scenario.Define<Context>()
            .WithEndpoint<Endpoint>(endpoint => endpoint.When(session => session.SendLocal(new EmptyMessage())))
            .Done(c => c.ReceivePipelineCompleted)
            .Run();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.BodyLength, Is.Zero, "protobuf writes a message without fields as zero bytes");
            Assert.That(context.Handled, Is.False, "Core skips deserialization for a zero-length body");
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