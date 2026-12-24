-- If another transaction has inserted the same key and is still running, PostgreSQL makes this wait for
-- it. If that one commits, nothing is inserted here. If it rolls back, this insert goes through.
INSERT INTO idempotency_keys (user_id, key, fingerprint)
VALUES (@UserId, @Key, @Fingerprint)
ON CONFLICT (user_id, key) DO NOTHING;
