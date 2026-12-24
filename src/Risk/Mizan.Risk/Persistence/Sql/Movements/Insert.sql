INSERT INTO movements (transaction_id, wallet_id, other_wallet_id, amount, occurred_at)
VALUES (@TransactionId, @SenderId, @RecipientId, -@Amount::numeric, @OccurredAt),
       (@TransactionId, @RecipientId, @SenderId, @Amount, @OccurredAt);
