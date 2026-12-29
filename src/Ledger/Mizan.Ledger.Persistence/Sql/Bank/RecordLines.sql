-- Two statements of the same day overlap. What is there already does not change any more, and does not count again.
WITH added AS (
    INSERT INTO bank_lines (currency, id, reference, amount, booked_at, text)
    SELECT @Currency, line.id, coalesce(line.reference, md5(@Currency || line.id)::uuid), line.amount, line.booked_at, line.text
    FROM unnest(@Ids::text[], @References::uuid[], @Amounts::numeric[], @BookedAt::timestamptz[], @Texts::text[])
        AS line (id, reference, amount, booked_at, text)
    ON CONFLICT (currency, id) DO NOTHING
    RETURNING amount
)
UPDATE bank_accounts
SET balance = balance + coalesce((SELECT sum(amount) FROM added), 0),
    lines = lines + (SELECT count(*) FROM added)
WHERE currency = @Currency;
