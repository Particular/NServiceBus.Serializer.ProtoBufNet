# NServiceBus.ProtoBuf

NServiceBus.ProtoBuf serializes NServiceBus messages with [Protocol Buffers](https://protobuf.dev/), using [protobuf-net](https://github.com/protobuf-net/protobuf-net). It is part of the [Particular Service Platform](https://particular.net/service-platform), which includes [NServiceBus](https://particular.net/nservicebus) and [tools for building, monitoring, and debugging distributed systems](https://docs.particular.net/platform/).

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
