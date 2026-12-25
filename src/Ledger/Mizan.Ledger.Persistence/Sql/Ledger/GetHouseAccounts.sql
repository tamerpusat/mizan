SELECT settlement.id AS settlement_id,
       in_transit.id AS in_transit_id
FROM accounts AS settlement
JOIN accounts AS in_transit ON in_transit.currency = settlement.currency
WHERE settlement.kind = 'Settlement'
  AND in_transit.kind = 'InTransit'
  AND settlement.currency = @Currency;
