-- Empty if the money has not gone to another customer, but to an account at a bank.
ALTER TABLE movements ALTER COLUMN other_wallet_id DROP NOT NULL;
