INSERT INTO outbox_messages (id, type, payload, occurred_at, next_attempt_at)
VALUES (@Id, @Type, @Payload::jsonb, @OccurredAt, @OccurredAt);
