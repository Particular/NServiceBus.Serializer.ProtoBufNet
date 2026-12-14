# NServiceBus.Serializer.ProtoBufNet

NServiceBus.Serializer.ProtoBufNet serializes NServiceBus messages with [Protocol Buffers](https://protobuf.dev/), using [protobuf-net](https://github.com/protobuf-net/protobuf-net). It is part of the [Particular Service Platform](https://particular.net/service-platform), which includes [NServiceBus](https://particular.net/nservicebus) and [tools for building, monitoring, and debugging distributed systems](https://docs.particular.net/platform/).

## Usage

```csharp
endpointConfiguration.UseSerialization<ProtoBufSerializer>();
```

Message types must be described to protobuf-net, either with `[ProtoContract]` and `[ProtoMember]` attributes or with a custom `RuntimeTypeModel`:

```csharp
var model = RuntimeTypeModel.Create();
model.IncludeDateTimeKind = true;

var serialization = endpointConfiguration.UseSerialization<ProtoBufSerializer>();
serialization.RuntimeTypeModel(model);
```

The serializer sets the [content type header](https://docs.particular.net/nservicebus/messaging/headers#serialization-headers-nservicebus-contenttype) to `protobuf`. Use `ContentTypeKey` to change it, for example when the serializer is used as an [additional deserializer](https://docs.particular.net/nservicebus/serialization/#specifying-additional-deserializers):

```csharp
var serialization = endpointConfiguration.UseSerialization<ProtoBufSerializer>();
serialization.ContentTypeKey("application/protobuf");
```

[Messages defined as interfaces](https://docs.particular.net/nservicebus/messaging/messages-as-interfaces) are not supported. Use a class that implements the interface instead.

## Dates and times

By default, protobuf-net writes `DateTime` and `TimeSpan` in its own format (`bcl.DateTime` and `bcl.TimeSpan`), which only protobuf-net can read. Other protobuf implementations, such as Google.Protobuf, Go, Java or Python, use the well-known types `google.protobuf.Timestamp` and `google.protobuf.Duration`. Reading one format as the other depends on the value: some values fail to deserialize, while others, such as dates with whole seconds, are read without an error as a different date.

To exchange dates and times with systems that do not use protobuf-net, for example through [CloudEvents](https://docs.particular.net/nservicebus/cloudevents/), set the protobuf-net compatibility level on the message contracts to `Level240` or higher. Apply it to the whole messages assembly:

```csharp
[assembly: ProtoBuf.CompatibilityLevel(ProtoBuf.CompatibilityLevel.Level300)]
```

or to a single message type:

```csharp
[ProtoContract]
[CompatibilityLevel(CompatibilityLevel.Level300)]
public class OrderCreated : IMessage
{
    [ProtoMember(1)]
    public string OrderId { get; set; }

    [ProtoMember(2)]
    public DateTime CreatedAt { get; set; }
}
```

The matching field in the `.proto` schema used by the other system is:

```proto
import "google/protobuf/timestamp.proto";

google.protobuf.Timestamp created_at = 2;
```

| Compatibility level | `DateTime` and `TimeSpan` | `Guid` and `decimal` |
| --- | --- | --- |
| `Level200` (default) | `bcl.DateTime` and `bcl.TimeSpan` | `bcl.Guid` and `bcl.Decimal` |
| `Level240` | `google.protobuf.Timestamp` and `google.protobuf.Duration` | `bcl.Guid` and `bcl.Decimal` |
| `Level300` | `google.protobuf.Timestamp` and `google.protobuf.Duration` | `string` |

`Level300` is recommended for contracts shared with other platforms, because protobuf has no `Guid` or `decimal` type and strings are the common representation.

Things to keep in mind:

- `google.protobuf.Timestamp` has no time zone. Use UTC values; deserialized values have `DateTimeKind.Utc`. `RuntimeTypeModel.IncludeDateTimeKind` applies only to the default format.
- `Timestamp` has nanosecond precision and `DateTime` has 100-nanosecond precision, so values from other systems are truncated to 100 nanoseconds.
- Changing the compatibility level of an existing message type changes its wire format. Messages already in queues, delayed, or in the error queue that were written with the previous level either fail to deserialize or are read as a different date without an error. Process or drain those messages before switching, or introduce the change as a new message type.
