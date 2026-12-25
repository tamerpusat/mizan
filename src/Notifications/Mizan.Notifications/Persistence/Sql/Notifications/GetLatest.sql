SELECT id, user_id, kind, amount, currency, counterparty, reason, created_at
FROM notifications
WHERE user_id = @UserId
ORDER BY created_at DESC, id DESC
LIMIT @Limit;
