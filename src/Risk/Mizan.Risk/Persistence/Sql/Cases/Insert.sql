INSERT INTO cases (id, wallet_id, pattern, is_urgent, received, sent, count, opened_at, status)
VALUES (@Id, @WalletId, @Pattern, @IsUrgent, @Received, @Sent, @Count, @OpenedAt, @Status);
