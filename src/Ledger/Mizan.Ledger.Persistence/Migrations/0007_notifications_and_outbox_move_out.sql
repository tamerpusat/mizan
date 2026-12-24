-- Notifications have become a service of their own, with a database of its own. What the ledger has to tell others
-- now goes through the outbox in the schema "messaging", which all services build in the same way.
DROP TABLE notifications;
DROP TABLE outbox_messages;
