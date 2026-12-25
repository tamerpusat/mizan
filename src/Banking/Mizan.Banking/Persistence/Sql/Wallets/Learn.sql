-- News can overtake each other, so only what is newer than the latest counts.
INSERT INTO wallets (id, owner_id, currency, is_frozen, as_of)
VALUES (@Id, @OwnerId, @Currency, @IsFrozen, @AsOf)
ON CONFLICT (id) DO UPDATE
SET is_frozen = excluded.is_frozen,
    as_of     = excluded.as_of
WHERE wallets.as_of < excluded.as_of;
