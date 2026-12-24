DELETE FROM outbox_messages
WHERE id = ANY (@Ids);
