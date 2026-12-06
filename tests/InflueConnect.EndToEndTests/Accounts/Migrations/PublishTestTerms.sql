-- Data migration for the isolated terms test database.
BEGIN;

UPDATE accounts.terms_versions
SET is_current = false
WHERE version = '2026-12-01';

INSERT INTO accounts.terms_versions (version, published_at, path, is_current)
VALUES ('2026-12-06-teste', '2026-12-06T12:00:00Z', '/termos/2026-12-06-teste', true);

COMMIT;
