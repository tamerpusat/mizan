INSERT INTO users (id, email, full_name, password_hash, role, registered_at)
VALUES (@Id, @Email, @FullName, @PasswordHash, @Role, @RegisteredAt)
ON CONFLICT (email) DO NOTHING;
