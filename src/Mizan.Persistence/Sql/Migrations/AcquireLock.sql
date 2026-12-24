-- The number has no meaning, it only has to be the same for every instance of this application.
-- PostgreSQL releases the lock when the transaction ends, even if the process is killed.
SELECT pg_advisory_xact_lock(6494260001);
