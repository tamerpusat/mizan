-- The trace in which the event was raised, written as in the traceparent header of W3C Trace Context. It
-- connects a payment with what happens because of it, although that happens later and somewhere else.
ALTER TABLE outbox_messages ADD COLUMN trace_parent text;
