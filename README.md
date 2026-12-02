# BrainiApp API

## Local setup

1. Apply `database/upgrade_brainiapp.sql` once per database. It records its schema version and is safe to rerun.
2. Set a local JWT key and replace the existing admin password:

```powershell
./scripts/setup-local-secrets.ps1
```

The script prompts for the new password, stores it temporarily in .NET User Secrets, updates the admin hash once, and removes the temporary secret. User creation is admin-only. Admin can reset another account from the PWA. Password hashes use PBKDF2-SHA256.

3. Start the API with the HTTPS launch profile:

```powershell
dotnet run --project src/BrainiApp.Presentation/BrainiApp.Presentation.csproj --launch-profile https
```

Trust the local .NET development HTTPS certificate (`dotnet dev-certs https --trust`) before signing in from the browser.

Swagger is available at `https://localhost:7050/swagger` in Development. Set `Cors:Origins` through local configuration if the PWA is served from a different origin.

## Checks

```powershell
dotnet build BrainiApp.Api.sln --no-restore
```
