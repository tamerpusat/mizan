UPDATE top_ups
SET status       = @Status,
    next_step_at = @NextStepAt,
    finished_at  = @FinishedAt
WHERE id = @Id;
