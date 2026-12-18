namespace NServiceBus.Serializer.ProtoBufNet.AcceptanceTests;

using AcceptanceTesting;
using NUnit.Framework;
using ProtoBuf;

public class When_sending_a_derived_message
{
    [Test]
    public async Task Should_invoke_handlers_for_the_base_type_with_base_members()
    {
        var context = await Scenario.Define<Context>()
            .WithEndpoint<Endpoint>(endpoint => endpoint.When(session => session.SendLocal(new DerivedMessage { BaseProperty = "BaseValue", DerivedProperty = "DerivedValue" })))
            .Done(c => c.BaseHandlerInvoked && c.DerivedHandlerInvoked)
            .Run();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(context.BasePropertyInBaseHandler, Is.EqualTo("BaseValue"));
            Assert.That(context.BasePropertyInDerivedHandler, Is.EqualTo("BaseValue"));
            Assert.That(context.DerivedProperty, Is.EqualTo("DerivedValue"));
        }
    }

    public class Context : ScenarioContext
    {
        public bool BaseHandlerInvoked { get; set; }
        public bool DerivedHandlerInvoked { get; set; }
        public string? BasePropertyInBaseHandler { get; set; }
        public string? BasePropertyInDerivedHandler { get; set; }
        public string? DerivedProperty { get; set; }
    }

    public class Endpoint : EndpointConfigurationBuilder
    {
        public Endpoint() => EndpointSetup<DefaultServer>();

        public class BaseMessageHandler(Context testContext) : IHandleMessages<BaseMessage>
        {
            public Task Handle(BaseMessage message, IMessageHandlerContext context)
            {
                testContext.BasePropertyInBaseHandler = message.BaseProperty;
                testContext.BaseHandlerInvoked = true;
                return Task.CompletedTask;
            }
        }

        public class DerivedMessageHandler(Context testContext) : IHandleMessages<DerivedMessage>
        {
            public Task Handle(DerivedMessage message, IMessageHandlerContext context)
            {
                testContext.BasePropertyInDerivedHandler = message.BaseProperty;
                testContext.DerivedProperty = message.DerivedProperty;
                testContext.DerivedHandlerInvoked = true;
                return Task.CompletedTask;
            }
        }
    }

    [ProtoContract]
    [ProtoInclude(10, typeof(DerivedMessage))]
    public class BaseMessage : IMessage
    {
        [ProtoMember(1)]
        public string? BaseProperty { get; set; }
    }

    [ProtoContract]
    public class DerivedMessage : BaseMessage
    {
        [ProtoMember(2)]
        public string? DerivedProperty { get; set; }
    }
}