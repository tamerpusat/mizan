SELECT count(*) AS unfinished,
       min(requested_at) AS oldest
FROM payouts
WHERE finished_at IS NULL;
