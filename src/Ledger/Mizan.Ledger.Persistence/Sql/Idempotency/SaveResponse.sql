UPDATE idempotency_keys
SET response = @Response::jsonb
WHERE user_id = @UserId
  AND key = @Key;
