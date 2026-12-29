UPDATE bank_days
SET next_step_at = @NextStepAt,
    requested_at = @RequestedAt
WHERE day = @Day;
