SELECT id, email, full_name, password_hash, role, registered_at
FROM users
WHERE email = @Email;
