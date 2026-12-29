-- An older statement can arrive after a newer one, and has nothing to add to it. Whoever has another part of a statement for the
-- same account waits here.
UPDATE bank_accounts
SET newest_until = greatest(newest_until, @Until),
    newest_lines = CASE WHEN newest_until >= @Until THEN newest_lines ELSE @LinesInAll END
WHERE currency = @Currency;
