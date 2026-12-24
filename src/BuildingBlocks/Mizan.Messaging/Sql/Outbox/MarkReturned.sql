UPDATE messaging.outbox
SET returned_at = @Now
WHERE id = ANY (@Ids);
