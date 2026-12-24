SELECT owner.full_name
FROM accounts AS wallet
JOIN users AS owner ON owner.id = wallet.owner_id
WHERE wallet.id = @WalletId;
