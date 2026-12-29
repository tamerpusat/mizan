SELECT day, ends_at, lines_before::text, next_step_at, requested_at
FROM bank_days
WHERE next_step_at IS NOT NULL
FOR UPDATE;
