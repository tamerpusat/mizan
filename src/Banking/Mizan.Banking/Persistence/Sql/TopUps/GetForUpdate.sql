SELECT id, wallet_id, owner_id, amount, currency, started_at, status, next_step_at, finished_at
FROM top_ups
WHERE id = @Id
FOR UPDATE;
