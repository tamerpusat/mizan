-- An event that failed waits on purpose, until its next attempt is due. Only one that nobody has tried yet
-- shows that the workers do not keep up.
SELECT count(*) FILTER (WHERE given_up_at IS NULL)                       AS waiting,
       min(occurred_at) FILTER (WHERE given_up_at IS NULL AND attempts = 0) AS oldest_untried,
       count(*) FILTER (WHERE given_up_at IS NOT NULL)                   AS given_up
FROM outbox_messages;
