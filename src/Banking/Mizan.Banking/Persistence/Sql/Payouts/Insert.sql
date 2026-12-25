INSERT INTO payouts (
    id, amount, currency, iban, recipient_name, requested_at, status, unanswered, next_step_at, trace_parent)
VALUES (
    @Id, @Amount, @Currency, @Iban, @RecipientName, @RequestedAt, @Status, @Unanswered, @NextStepAt, @TraceParent);
