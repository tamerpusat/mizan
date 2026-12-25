INSERT INTO ledger_transactions (id, type, amount, currency, description, initiated_by, follow_up_of, posted_at)
VALUES (@Id, @Type, @Amount, @Currency, @Description, @InitiatedBy, @FollowUpOf, @PostedAt);
