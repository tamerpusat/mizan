-- One word, such as "AccountClosed". The sentence for it is written when it is read, like everything else.
ALTER TABLE notifications ADD COLUMN reason text;
