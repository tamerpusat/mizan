SELECT currency, at_bank, in_ledger
FROM bank_differences
WHERE reference = @Reference;
