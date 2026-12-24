SELECT fingerprint, response
FROM idempotency_keys
WHERE user_id = @UserId
  AND key = @Key;
