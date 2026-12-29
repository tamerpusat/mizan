SELECT id AS reference, true AS is_top_up
FROM top_ups
WHERE id = ANY (@References)
  AND status <> 'Paid'
UNION ALL
SELECT id, false
FROM payouts
WHERE id = ANY (@References)
  AND finished_at IS NULL;
