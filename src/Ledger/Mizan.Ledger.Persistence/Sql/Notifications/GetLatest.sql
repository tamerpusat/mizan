SELECT id, kind, amount, currency, counterparty, created_at
FROM notifications
WHERE user_id = @UserId
ORDER BY created_at DESC
LIMIT @Limit;
