-- Also changes something if there is nothing to change, because that is what makes everybody else wait. Otherwise two
-- instances could deal with two transfers of the same wallet at the same moment, and each would miss the other one.
-- ORDER BY, so that neither of them can wait for a wallet that the other one holds.
INSERT INTO wallets (id, number, owner_name, currency)
SELECT wallet.id, wallet.number, wallet.owner_name, @Currency
FROM unnest(@Ids::uuid[], @Numbers::text[], @OwnerNames::text[]) AS wallet (id, number, owner_name)
ORDER BY wallet.id
ON CONFLICT (id) DO UPDATE SET owner_name = excluded.owner_name;
