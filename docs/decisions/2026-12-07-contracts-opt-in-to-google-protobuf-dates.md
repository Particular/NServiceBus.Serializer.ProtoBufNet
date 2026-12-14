# Contracts opt in to Google protobuf dates and times; the serializer keeps protobuf-net's default

**Date:** 2026-12-07
**Pull request:** [#10](https://github.com/Particular/NServiceBus.Serializer.ProtoBufNet/pull/10)
**Related:**

- [protobuf-net compatibility levels](https://protobuf-net.github.io/protobuf-net/compatibilitylevel.html)
- [`google.protobuf.Timestamp`](https://protobuf.dev/reference/protobuf/google.protobuf/#timestamp)
- [CloudEvents in NServiceBus](https://docs.particular.net/nservicebus/cloudevents)

## Context

protobuf-net and the other protobuf implementations write `DateTime` and `TimeSpan` in different formats:

| Writer | `DateTime` | `TimeSpan` |
| --- | --- | --- |
| protobuf-net, `CompatibilityLevel.Level200` (its default) | `bcl.DateTime` | `bcl.TimeSpan` |
| protobuf-net, `Level240` or higher | `google.protobuf.Timestamp` | `google.protobuf.Duration` |
| Google.Protobuf, Go, Java, Python and other implementations | `google.protobuf.Timestamp` | `google.protobuf.Duration` |

Both formats use the same field number and wire type, so a reader expecting one format reads the other without
detecting the mismatch. Whether it fails depends on the value. Measured with protobuf-net 3.4.51:

| Written as | Read as | Value | Result |
| --- | --- | --- | --- |
| `Timestamp` (Google.Protobuf) | `bcl.DateTime` | 2026-12-03 09:30:15.1234567 | `ProtoException: Unknown timescale` |
| `Timestamp` (Google.Protobuf) | `bcl.DateTime` | 2026-12-04 09:23:00 | 5998-06-17 04:40:19, no error |
| `bcl.DateTime` (protobuf-net default) | `Timestamp` (`Level300`) | 2026-12-03 09:30:15 | 2083-11-04 19:00:30, no error |
| `bcl.DateTime` (protobuf-net default) | `Timestamp` (`Level300`) | 2026-12-03 09:30:15.1234567 | `OverflowException` |

Endpoints now receive protobuf messages from systems that are not .NET, for example as CloudEvents. Those systems
write `Timestamp`, so a contract at protobuf-net's default level reads their dates wrong.

The decision had to meet these constraints:

- Messages written by the community `NServiceBus.ProtoBuf` package, which uses the default level, must still
  deserialize after an endpoint migrates to this package. They sit in queues, in delayed delivery, and in the error
  queue, and endpoints that have not migrated keep sending them.
- The serializer uses `RuntimeTypeModel.Default` unless the user passes a model with `RuntimeTypeModel(...)`.
  `RuntimeTypeModel.Default` is process-wide and shared with any other protobuf-net code in the application.
- The format of a field is fixed by its contract. The serializer cannot tell from the bytes which format a sender
  used.

## Decision

1. **The serializer does not set a compatibility level.** It writes what protobuf-net writes for the model it is
   given, which is `Level200` unless the contract or the model says otherwise.
2. **Contracts exchanged with other platforms set `CompatibilityLevel.Level240` or higher**, either on the type
   with `[CompatibilityLevel(...)]` or for the whole messages assembly with
   `[assembly: CompatibilityLevel(...)]`. `Level300` is recommended, because it also writes `Guid` and `decimal`
   as strings, which other platforms can read.
3. **The README documents the formats**, the recommended level, and the risk of changing the level of an existing
   contract.

## Consequences

- Contracts exchanged only between NServiceBus endpoints are unaffected by a migration from the community package.
  Messages in flight keep their format.
- A contract shared with another platform reads dates wrong until someone sets the level, and it can do so
  without an error. Mitigation: the README section, and the unit tests in `MessageSerializerTests`, which show a
  `Level300` contract reading a `google.protobuf.Timestamp` written by Google.Protobuf and a contract at the
  default level failing to read it. Accepted: the serializer cannot detect the mismatch, so documentation is the
  only safeguard.
- Changing the level of an existing contract changes its wire format, with the failures in the table above for
  messages written before the change. Mitigation: the README tells users to drain those messages first, or to
  introduce the new level on a new message type.
- `RuntimeTypeModel.IncludeDateTimeKind` applies only to `bcl.DateTime`. `Timestamp` has no time zone, so values
  read at `Level240` or higher have `DateTimeKind.Utc`. Documented in the README.
- At `Level240` or higher, protobuf-net writes a `DateTime` with `DateTimeKind.Local` without converting it to
  UTC. Measured with protobuf-net 3.4.51 in `Europe/Stockholm`, 12:00+01:00 is read as 12:00 UTC, one hour off,
  without an error. Mitigation: the README tells users to send UTC values. Accepted: the serializer does not
  inspect or convert message properties.
- Follow-up: reconsider the default in a major version. A major version allows the change in wire format, with a
  migration path for messages in flight. It does not remove the need for the serializer to own a separate model,
  because the level of `RuntimeTypeModel.Default` cannot be changed; see the first alternative below.

## Alternative approaches

The point of leverage is who chooses the format: the serializer for every contract, or each contract. It returns
whenever a user reports wrong dates from another platform.

### Set `Level300` as the default in the serializer

The option most likely to return. protobuf-net does not allow changing the level of `RuntimeTypeModel.Default`:
setting `DefaultCompatibilityLevel` on it throws `InvalidOperationException`. The serializer would have to create
and own a separate model with `DefaultCompatibilityLevel` set, instead of using `RuntimeTypeModel.Default`. That
model would not see configuration that the application applies to `RuntimeTypeModel.Default`, such as types added at
runtime or surrogates, so NServiceBus messages would serialize differently from the same types used elsewhere in the
application. A model passed with `RuntimeTypeModel(...)` belongs to the user, and the serializer would have to change
its level or leave it unchanged.

Rejected: it also changes the wire format of every contract that already uses the community package. Messages written
before the migration, and messages from endpoints that have not migrated, fail to deserialize or are read as a
different date without an error. The first release of this package could have set a different default without breaking
its own users, but not without breaking those who migrate.

### Make the default configurable in the serializer

A setting such as `UseCompatibilityLevel(CompatibilityLevel.Level300)` that applies to the model. Rejected for now:
it adds public API for what protobuf-net already supports, through the contract attributes or a model passed with
`RuntimeTypeModel(...)` with `DefaultCompatibilityLevel` set. Credible if users ask for a single switch.

### Detect the format when reading

Rejected. Both formats use the same field number and wire type, and some values are valid in both, as the table
shows. Detection would guess, and a wrong guess produces a wrong date without an error.
