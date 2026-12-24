CREATE TABLE ledger_transactions (
    id           uuid           PRIMARY KEY,
    type         text           NOT NULL CHECK (type IN ('Deposit', 'Transfer', 'Reversal')),
    amount       numeric(19, 2) NOT NULL CHECK (amount > 0),
    currency     text           NOT NULL,
    description  text,
    initiated_by uuid           NOT NULL REFERENCES users (id),
    -- UNIQUE: whatever the application does, a transaction can be reversed only once.
    reversal_of  uuid           UNIQUE REFERENCES ledger_transactions (id),
    posted_at    timestamptz    NOT NULL,

    UNIQUE (id, currency),
    CHECK ((type = 'Reversal') = (reversal_of IS NOT NULL))
);

CREATE INDEX ledger_transactions_by_time ON ledger_transactions (posted_at DESC);

CREATE TABLE ledger_entries (
    id             bigint         GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    transaction_id uuid           NOT NULL,
    account_id     uuid           NOT NULL,
    currency       text           NOT NULL,
    -- Negative when the account lost money, positive when it gained money.
    amount         numeric(19, 2) NOT NULL CHECK (amount <> 0),
    balance_after  numeric(19, 2) CHECK (balance_after >= 0),
    -- Copied from the transaction so that the daily limit can be checked with a single index.
    -- The copy cannot go stale, because neither row ever changes.
    posted_at      timestamptz    NOT NULL,

    -- The currency is part of both keys: an entry that mixes currencies cannot be stored.
    FOREIGN KEY (transaction_id, currency) REFERENCES ledger_transactions (id, currency),
    FOREIGN KEY (account_id, currency) REFERENCES accounts (id, currency)
);

CREATE INDEX ledger_entries_by_transaction ON ledger_entries (transaction_id);
CREATE INDEX ledger_entries_by_account ON ledger_entries (account_id, id DESC);
CREATE INDEX ledger_entries_by_account_and_time ON ledger_entries (account_id, posted_at);


-- Rule 1: history is never rewritten.
CREATE FUNCTION reject_ledger_change() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'The ledger is append-only: % on % is not allowed.', TG_OP, TG_TABLE_NAME
        USING ERRCODE = 'restrict_violation';
END;
$$;

CREATE TRIGGER append_only BEFORE UPDATE OR DELETE OR TRUNCATE ON ledger_transactions
    FOR EACH STATEMENT EXECUTE FUNCTION reject_ledger_change();

CREATE TRIGGER append_only BEFORE UPDATE OR DELETE OR TRUNCATE ON ledger_entries
    FOR EACH STATEMENT EXECUTE FUNCTION reject_ledger_change();


-- Rule 2: the entries of a transaction add up to zero. The check runs at commit, because the rows are
-- inserted one after the other. The argument names the column that holds the transaction's id.
CREATE FUNCTION assert_transaction_balances() RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE
    checked_id  uuid := (to_jsonb(NEW) ->> TG_ARGV[0])::uuid;
    entry_count bigint;
    difference  numeric;
BEGIN
    SELECT count(*), coalesce(sum(amount), 0)
    INTO entry_count, difference
    FROM ledger_entries
    WHERE transaction_id = checked_id;

    IF entry_count < 2 OR difference <> 0 THEN
        RAISE EXCEPTION 'Transaction % does not balance: % entries that add up to %.',
            checked_id, entry_count, difference
            USING ERRCODE = 'check_violation';
    END IF;

    RETURN NULL;
END;
$$;

CREATE CONSTRAINT TRIGGER must_balance AFTER INSERT ON ledger_transactions
    DEFERRABLE INITIALLY DEFERRED
    FOR EACH ROW EXECUTE FUNCTION assert_transaction_balances('id');

CREATE CONSTRAINT TRIGGER must_balance AFTER INSERT ON ledger_entries
    DEFERRABLE INITIALLY DEFERRED
    FOR EACH ROW EXECUTE FUNCTION assert_transaction_balances('transaction_id');
