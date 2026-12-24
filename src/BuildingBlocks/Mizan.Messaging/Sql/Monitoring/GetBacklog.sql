-- A message that failed waits on purpose, until its next attempt is due. Only one that nobody has tried yet shows
-- that the inbox is not emptied fast enough.
SELECT outbox.waiting         AS to_send,
       outbox.oldest          AS oldest_to_send,
       inbox.waiting          AS to_handle,
       inbox.oldest_untried   AS oldest_to_handle,
       inbox.given_up         AS given_up
FROM (SELECT count(*)         AS waiting,
             min(occurred_at) AS oldest
      FROM messaging.outbox) AS outbox
CROSS JOIN (SELECT count(*) FILTER (WHERE given_up_at IS NULL)                          AS waiting,
                   min(occurred_at) FILTER (WHERE given_up_at IS NULL AND attempts = 0) AS oldest_untried,
                   count(*) FILTER (WHERE given_up_at IS NOT NULL)                      AS given_up
            FROM messaging.inbox
            WHERE handled_at IS NULL) AS inbox;
