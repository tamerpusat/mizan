INSERT INTO bank_days (day, ends_at, lines_before, next_step_at, requested_at)
VALUES (@Day, @EndsAt, @LinesBefore::jsonb, @NextStepAt, @RequestedAt);
