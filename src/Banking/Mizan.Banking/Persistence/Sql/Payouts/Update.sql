UPDATE payouts
SET status       = @Status,
    reason       = @Reason,
    unanswered   = @Unanswered,
    next_step_at = @NextStepAt,
    finished_at  = @FinishedAt
WHERE id = @Id;
