INSERT INTO accounts (id, kind, currency, opened_at, owner_id, number, balance, daily_transfer_limit, status)
VALUES (@Id, 'Wallet', @Currency, @OpenedAt, @OwnerId, @Number, @Balance, @DailyTransferLimit, @Status)
ON CONFLICT (owner_id, currency) WHERE kind = 'Wallet' DO NOTHING;
