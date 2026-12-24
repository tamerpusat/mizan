DELETE FROM messaging.outbox
WHERE id = ANY (@Ids);
