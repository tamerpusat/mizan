-- The risk service can ask for a wallet to be frozen, and take that back.
ALTER TABLE accounts
    -- The case that has frozen the wallet. Empty if an operator has done it.
    ADD COLUMN frozen_for_case   uuid,
    -- From when the latest request is. Requests can overtake each other, and an older one comes too late.
    ADD COLUMN risk_requested_at timestamptz,
    ADD CONSTRAINT only_frozen_wallets_have_a_reason CHECK (frozen_for_case IS NULL OR status = 'Frozen');
