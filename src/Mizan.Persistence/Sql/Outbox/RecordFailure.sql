UPDATE outbox_messages
SET attempts        = @Attempts,
    next_attempt_at = @NextAttemptAt,
    last_error      = @Error,
    given_up_at     = @GivenUpAt
WHERE id = @Id;
