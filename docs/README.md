# Engineering context

## About this repository

NServiceBus.Serializer.ProtoBufNet serializes NServiceBus messages with Protocol Buffers, using [protobuf-net](https://github.com/protobuf-net/protobuf-net). It produces the NServiceBus.Serializer.ProtoBufNet NuGet package.

- `src/NServiceBus.Serializer.ProtoBufNet/` - the serializer
- `src/NServiceBus.Serializer.ProtoBufNet.Tests/` - unit tests and public API approvals
- `src/NServiceBus.Serializer.ProtoBufNet.AcceptanceTests/` - end-to-end tests that run an endpoint with the serializer
- `.github/workflows/` - CI pipelines

## Start here

- [README.md](../README.md) - how to configure the serializer
- [Serialization](https://docs.particular.net/nservicebus/serialization/) - how serializers fit into NServiceBus
- [protobuf-net](https://github.com/protobuf-net/protobuf-net) - the library the serializer uses
- [Contributing](https://docs.particular.net/platform/contributing) - contribution process

## Architecture and design

- [Dates and times](../README.md#dates-and-times) - why `DateTime` and `TimeSpan` values need a protobuf-net compatibility level to be exchanged with systems that do not use protobuf-net

## Upstream contracts

- [NServiceBus: Enclosed message types](https://github.com/Particular/NServiceBus/blob/master/docs/enclosed-message-types.md) - how core resolves the `NServiceBus.EnclosedMessageTypes` header to the message types passed to `Deserialize`, which the serializer requires because protobuf payloads carry no type information
- [NServiceBus: for downstream components](https://github.com/Particular/NServiceBus/blob/master/docs/README.md#for-downstream-components) - every contract NServiceBus documents for transports, persisters, and serializers

## Decisions and rationale

- [Architecture and design decisions](decisions/)
  - [Contracts opt in to Google protobuf dates and times](decisions/2026-12-07-contracts-opt-in-to-google-protobuf-dates.md) - why the serializer keeps protobuf-net's default date and time format, and contracts shared with other platforms set `CompatibilityLevel`

Keep this index current when a canonical source is added, replaced, or retired; link, do not copy.
