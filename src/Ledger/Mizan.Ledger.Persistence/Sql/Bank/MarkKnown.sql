-- As long as some of the lines are still on their way, their payments would seem to be missing at the bank.
UPDATE bank_accounts
SET known_until = newest_until
WHERE currency = @Currency
  AND lines = newest_lines
RETURNING true;
