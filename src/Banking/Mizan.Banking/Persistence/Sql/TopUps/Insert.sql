INSERT INTO top_ups (id, wallet_id, owner_id, amount, currency, started_at, status, next_step_at, trace_parent)
VALUES (@Id, @WalletId, @OwnerId, @Amount, @Currency, @StartedAt, @Status, @NextStepAt, @TraceParent);
