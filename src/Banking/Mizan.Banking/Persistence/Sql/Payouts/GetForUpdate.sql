SELECT id, amount, currency, iban, recipient_name, requested_at, status, reason, unanswered, next_step_at, finished_at
FROM payouts
WHERE id = @Id
FOR UPDATE;
