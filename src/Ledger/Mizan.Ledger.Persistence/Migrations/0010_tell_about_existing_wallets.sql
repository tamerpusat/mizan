-- Another service has to know now which wallets there are, and whom they belong to. It hears about every new one. This
-- tells it about those that are there already. On a new database there are none, and no outbox yet either.
DO $$
BEGIN
    IF to_regclass('messaging.outbox') IS NOT NULL THEN
        INSERT INTO messaging.outbox (id, name, payload, occurred_at)
        SELECT gen_random_uuid(),
               news.name,
               json_build_object(
                   'wallet', json_build_object(
                       'walletId', wallet.id,
                       'walletNumber', wallet.number,
                       'ownerId', wallet.owner_id,
                       'ownerName', owner.full_name),
                   'currency', wallet.currency),
               news.occurred_at
        FROM accounts AS wallet
        JOIN users AS owner ON owner.id = wallet.owner_id
        CROSS JOIN LATERAL (VALUES
            ('ledger.events.wallet-opened.v1', wallet.opened_at, true),
            -- When exactly it was frozen is not written down anywhere.
            ('ledger.events.wallet-frozen.v1', now(), wallet.status = 'Frozen')
        ) AS news (name, occurred_at, is_true)
        WHERE wallet.kind = 'Wallet'
          AND news.is_true;
    END IF;
END $$;
