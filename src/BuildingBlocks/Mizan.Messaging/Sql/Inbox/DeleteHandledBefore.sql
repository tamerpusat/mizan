DELETE FROM messaging.inbox
WHERE handled_at < @Time;
