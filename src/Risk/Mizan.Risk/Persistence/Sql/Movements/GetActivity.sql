-- The hour and the day end with the last transfer of the wallet, and not now: a message can arrive late.
SELECT wallet_id,
       coalesce(sum(amount) FILTER (WHERE amount > 0 AND age < interval '1 hour'), 0) AS received_in_an_hour,
       coalesce(-sum(amount) FILTER (WHERE amount < 0 AND age < interval '1 hour'), 0) AS sent_in_an_hour,
       coalesce(sum(amount) FILTER (WHERE amount > 0), 0) AS received_in_a_day,
       (count(DISTINCT other_wallet_id) FILTER (WHERE amount > 0))::integer AS senders_in_a_day,
       coalesce(-sum(amount) FILTER (WHERE is_almost_large), 0) AS sent_almost_large_in_a_day,
       (count(*) FILTER (WHERE is_almost_large))::integer AS almost_large_payments_in_a_day
FROM (
    SELECT wallet_id,
           other_wallet_id,
           amount,
           -amount >= @AlmostLargeAmount AND -amount < @LargeAmount AS is_almost_large,
           max(occurred_at) OVER (PARTITION BY wallet_id) - occurred_at AS age
    FROM movements
    WHERE wallet_id = ANY (@WalletIds)
) AS movement
WHERE age < interval '1 day'
GROUP BY wallet_id;
