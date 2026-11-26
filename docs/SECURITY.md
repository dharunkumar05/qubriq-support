# Qubriq Security & Hygiene

## Authentication & Authorization
- **JWT Bearer Tokens:** Signed with HMAC-SHA256 using `JWT_SIGNING_KEY` from environment/configuration (2-hour expiry) + 7-day rotated `RefreshToken`s stored in MySQL.
- **Password Hashing:** BCrypt (`BCrypt.Net-Next`) with per-password salt.
- **OAuth 2.0:** Google ID-token verification via `Google.Apis.Auth.GoogleJsonWebSignature.ValidateAsync` against `OAUTH_GOOGLE_CLIENT_ID`.
- **RBAC:** Enforced on all controllers via `[Authorize(Roles = ...)]` across 4 roles: `Admin`, `Dispatcher`, `BookingCustomer`, `ShipmentRecipient`.
- **Frontend Token Storage:** Access token stored in `sessionStorage` (`qubriq_access_token`) and attached by `apiClient.js`. Never logged to console.

## Secret Handling
- `.gitignore` excludes `.env`, `.env.*` (except `.env.example`), `appsettings.Development.json`, `*.pfx`, `*.key`, `*.pem`, `*.clixml`, `_Backups/`, and credential/audit exports.
- **Never commit** database passwords, JWT signing keys, OAuth secrets, routing API keys, or SMTP passwords.
