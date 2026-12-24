# 11. Measure with OpenTelemetry, and test what is measured

## Context

A log tells what happened to one payment. It does not tell whether payments are slower than yesterday, or where
the two seconds went that one of them took. And some things go wrong quietly: when nobody empties the outbox,
nothing is written into a log at all.

## Decision

**The use cases measure, and somebody else sends.** The use cases and the access to the database only need `Meter` and
`ActivitySource`, which are part of .NET. Only `Mizan.Hosting` knows OpenTelemetry. It sends measurements, traces and
logs to the address in `OTEL_EXPORTER_OTLP_ENDPOINT`, and without that address it sends nothing.

- **One pipeline behavior measures every use case.** A new one is on the dashboard without a line of code. It
  also tells a refusal from a failure. "The balance is too low" is a good answer, and nobody should be woken up
  for it.
- **A trace does not end at the outbox.** The id of the trace is stored together with the event. So the trace of
  a payment also shows how its recipient was told, a moment later and in another transaction.
- **Every statement appears under the name of its `.sql` file**, even when several of them travel together.
  "`Wallets.GetForUpdate` took 400 ms" can be understood at a glance.
- **Alerts are about what customers notice**: payments fail, payments are slow, the news does not arrive. The
  charts further down on the dashboard help to find out why. Every alert leads to a chapter of the
  [runbook](../runbook.md).
- **The dashboard and the alerts are tested.** They are files that no compiler reads. When a measurement is
  renamed, a chart stays empty and an alert stays silent, which looks exactly like good news. So one test compares
  every name in them with what the application really reports. Others replay accidents and check that the right
  alert goes off, and only that one.

## Alternatives

- **An endpoint for Prometheus** is the classic way. Prometheus would have to find every instance, and traces
  and logs would need a way of their own.
- **The library of a product** such as Application Insights or Datadog would tie the code to that product. All
  of them understand OpenTelemetry.
- **Only the ready-made instrumentation** for HTTP and SQL costs no code. But it does not know what a payment
  is, and it ends where the outbox begins.

## Consequences

Every statement of every payment becomes a span. That is what one wants to see on a computer for development, but
with many payments it is a lot of data. `OTEL_TRACES_SAMPLER=parentbased_traceidratio` keeps only some of the
traces. The measurements are complete in any case.
