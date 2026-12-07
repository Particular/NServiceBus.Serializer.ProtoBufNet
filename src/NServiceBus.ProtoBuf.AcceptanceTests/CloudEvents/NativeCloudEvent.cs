namespace NServiceBus.ProtoBuf.AcceptanceTests.CloudEvents;

using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using NServiceBus.Pipeline;

// Replaces an outgoing NServiceBus message with a native CloudEvent, as an external system would send it.
// The body is replaced after serialization and the headers at dispatch, so no NServiceBus headers remain.
public sealed class NativeCloudEvent(Func<string, Dictionary<string, string>> createHeaders, byte[] body)
{
    public static Task SendLocal(IMessageSession session, object message)
    {
        var options = new SendOptions();
        options.RouteToThisEndpoint();
        options.SetHeader(MarkerHeader, bool.TrueString);
        return session.Send(message, options);
    }

    public void RegisterIn(EndpointConfiguration configuration)
    {
        configuration.Pipeline.Register(new ReplaceBodyBehavior(body), "Replaces the serialized body with the native CloudEvent body");
        configuration.Pipeline.Register(new ReplaceHeadersBehavior(createHeaders), "Replaces all headers with the native CloudEvent headers");
    }

    // A protobuf payload written with Google.Protobuf, the way a non-.NET sender produces it from this schema:
    // message OrderCreated { string order_id = 1; int32 quantity = 2; google.protobuf.Timestamp created_at = 3; }
    public static byte[] OrderCreatedFromForeignSender(string orderId, int quantity, DateTime createdAtUtc)
    {
        using var buffer = new MemoryStream();
        var output = new CodedOutputStream(buffer);
        output.WriteTag(1, WireFormat.WireType.LengthDelimited);
        output.WriteString(orderId);
        output.WriteTag(2, WireFormat.WireType.Varint);
        output.WriteInt32(quantity);
        output.WriteTag(3, WireFormat.WireType.LengthDelimited);
        output.WriteBytes(Timestamp.FromDateTime(createdAtUtc).ToByteString());
        output.Flush();
        return buffer.ToArray();
    }

    const string MarkerHeader = "NServiceBus.ProtoBuf.AcceptanceTests.SendAsNativeCloudEvent";

    sealed class ReplaceBodyBehavior(byte[] body) : IBehavior<IOutgoingPhysicalMessageContext, IOutgoingPhysicalMessageContext>
    {
        public Task Invoke(IOutgoingPhysicalMessageContext context, Func<IOutgoingPhysicalMessageContext, Task> next)
        {
            if (context.Headers.ContainsKey(MarkerHeader))
            {
                context.UpdateMessage(body);
            }

            return next(context);
        }
    }

    sealed class ReplaceHeadersBehavior(Func<string, Dictionary<string, string>> createHeaders) : IBehavior<IDispatchContext, IDispatchContext>
    {
        public Task Invoke(IDispatchContext context, Func<IDispatchContext, Task> next)
        {
            foreach (var operation in context.Operations)
            {
                var headers = operation.Message.Headers;
                if (!headers.ContainsKey(MarkerHeader))
                {
                    continue;
                }

                headers.Clear();
                foreach (var header in createHeaders(operation.Message.MessageId))
                {
                    headers[header.Key] = header.Value;
                }

                // Recoverability reads the message ID from the wrapped message and the pipeline from the unwrapped one.
                // Keeping both equal lets the acceptance testing framework correlate a failure with its recoverability action.
                headers[Headers.MessageId] = operation.Message.MessageId;
            }

            return next(context);
        }
    }
}
