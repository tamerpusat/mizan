SELECT EXISTS (
    SELECT 1
    FROM accounts
    WHERE id = @WalletId
      AND owner_id = @OwnerId);
