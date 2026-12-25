-- Money that goes to a bank has left one wallet, and has not arrived in another.
INSERT INTO movements (transaction_id, wallet_id, other_wallet_id, amount, occurred_at)
SELECT @TransactionId, wallet_id, other_wallet_id, amount, @OccurredAt
FROM (VALUES
    (@SenderId::uuid, @RecipientId::uuid, -@Amount::numeric),
    (@RecipientId, @SenderId, @Amount)
) AS movement (wallet_id, other_wallet_id, amount)
WHERE wallet_id IS NOT NULL;
