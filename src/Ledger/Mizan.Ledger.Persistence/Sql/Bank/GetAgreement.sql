SELECT (SELECT count(*) FROM bank_differences WHERE note IS NULL) AS unexplained,
       (SELECT min(coalesce(known_until, opened_at)) FROM bank_accounts) AS known_until;
