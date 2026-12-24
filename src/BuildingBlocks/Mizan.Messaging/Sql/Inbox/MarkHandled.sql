UPDATE messaging.inbox
SET handled_at = @Now,
    payload    = NULL,
    last_error = NULL
WHERE id = ANY (@Ids);
