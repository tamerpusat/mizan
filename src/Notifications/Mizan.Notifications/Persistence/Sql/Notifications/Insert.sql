INSERT INTO notifications (id, user_id, kind, amount, currency, counterparty, reason, created_at)
VALUES (@Id, @UserId, @Kind, @Amount, @Currency, @Counterparty, @Reason, @CreatedAt);
