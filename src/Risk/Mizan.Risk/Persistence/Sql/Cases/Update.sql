UPDATE cases
SET pattern    = @Pattern,
    is_urgent  = @IsUrgent,
    received   = @Received,
    sent       = @Sent,
    count      = @Count,
    status     = @Status,
    decided_by = @DecidedBy,
    decided_at = @DecidedAt
WHERE id = @Id;
