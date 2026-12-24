SELECT suspicion.id,
       wallet.number AS wallet_number,
       wallet.owner_name,
       wallet.currency,
       suspicion.pattern,
       suspicion.is_urgent,
       suspicion.received,
       suspicion.sent,
       suspicion.count,
       suspicion.opened_at
FROM cases AS suspicion
JOIN wallets AS wallet ON wallet.id = suspicion.wallet_id
WHERE suspicion.status = 'Open'
ORDER BY suspicion.is_urgent DESC, suspicion.opened_at
LIMIT @Limit;
