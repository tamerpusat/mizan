DELETE FROM outbox_messages
WHERE id = @Id;
