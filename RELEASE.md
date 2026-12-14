# Release configuration

The mobile app talks to the FoodShareUSA API; only the API connects to Supabase. Never place the Supabase database password or a service-role key in the mobile app.

## API host

Set the API host's environment to `Production` and configure these secrets/settings:

- `ConnectionStrings__Orders`: the Supabase PostgreSQL ADO.NET connection string from the Supabase dashboard, with SSL enabled.
- `Auth__SigningKey`: a private random value at least 32 bytes long.
- `Auth__Issuer` and `Auth__Audience`: keep consistent with the API defaults or set both explicitly.
- `Email__Smtp__Host`, `Email__Smtp__From`, and, as needed, `Email__Smtp__Port`, `Email__Smtp__UserName`, `Email__Smtp__Password`, and `Email__Smtp__EnableSsl`: required for password-reset email in Production.
- `Supabase__Url` and `Supabase__AnonKey`: required by the API to validate Supabase Auth sessions. Keep the anon/publishable key in host configuration, not the database connection string.

Outside Development the API defaults to PostgreSQL and maps its tables to the `foodshareusa` schema. **Do not assume startup creates those tables in Supabase:** EF Core's `EnsureCreated` can skip initialization when other schemas already contain tables, and it does not upgrade existing tables. The checked-in migrations target SQLite, not PostgreSQL. A reviewed PostgreSQL initialization and upgrade process must be applied and verified before release. Demo accounts and catalog data are intentionally not seeded in Production; load and verify the real restaurant/menu catalog before opening the app to users.

The API readiness endpoint is `/health/ready`; it checks database connectivity, not whether the application schema is complete.

## Azure Container Apps API hosting

The API is an ASP.NET Core service; Supabase hosts its PostgreSQL database and Auth, while Azure Container Apps hosts the API. The deployment files are under `infra/`. From an authenticated Azure CLI session with an active subscription:

1. Create a resource group in a region that supports Container Apps, then deploy `infra/foundation.bicep` (private ACR, a pre-authorized user-assigned image-pull identity, Container Apps environment, and Log Analytics). Record the `registryName`, `environmentName`, `acrPullIdentityResourceId`, and `location` outputs.
2. Build and push the API image from the repository root with `az acr build --registry <registryName> --image foodshareusa-api:v1 --file FoodShareUSA.Api/Dockerfile .`. The Dockerfile listens on port 8080; the Container Apps ingress and readiness probe target the same port.
3. Run `infra/foodshareusa-postgresql-initial.sql` in the Supabase SQL Editor **only if** the `foodshareusa` schema has no existing tables or views. It refuses to overwrite an existing application schema and runs transactionally. This script creates the initial schema from the current EF model; future model changes need reviewed PostgreSQL migrations.
4. Deploy `infra/containerapp.bicep` with the app, registry/environment/image names, `acrPullIdentityResourceId`, and secure parameters for the Supabase PostgreSQL connection string, a random JWT signing key (32+ bytes), and the Supabase anon/publishable key. Bicep marks credentials as secure parameters and the template stores them as Container Apps secrets. Do not pass real secret values on a command line or commit a parameter file; use a secure deployment method. Configure SMTP parameters to enable production password-reset emails.
5. Use the template's `apiBaseUrl` output as `ApiSettings:BaseUrl` when publishing the Windows client. Verify the output's `/health/ready` endpoint before distributing the client.

The API database connection string must include SSL, for example `Host=db.<project-ref>.supabase.co;Port=5432;Database=postgres;Username=<least-privilege-app-user>;Password=<secret>;SSL Mode=Require`. Prefer a dedicated PostgreSQL login limited to the `foodshareusa` schema instead of using the Supabase `postgres` owner account. Do not put secret values in source control or the MAUI client. Container Apps keeps one minimum replica because the API includes a background matching worker; this has a continuous hosting cost.

## Google and Apple sign-in

Enable Google and Apple providers in the Supabase Dashboard under Authentication > Sign In / Providers, and configure each provider's credentials and Supabase callback URL. Add `foodshareusa://auth-callback` to the Supabase Auth redirect URL allow list. The API validates the resulting Supabase access token against the Supabase Auth user endpoint and then issues the app's normal API session; the Supabase database password and service-role key are never sent to the app.

Set `Supabase:AnonKey` in `FoodShareUSA/appsettings.json` to the project's public anon/publishable key for mobile OAuth. Configure the matching `Supabase__AnonKey` on the API host. The app callback is registered for Android, iOS, and Mac Catalyst. MAUI WebAuthenticator is not supported on Windows; the app reports this when a social sign-in button is selected there.

Before producing a Release package, set `ApiSettings:BaseUrl` in `FoodShareUSA/appsettings.json` to the deployed API's HTTPS base URL (include a trailing slash). Release builds reject an empty or non-HTTPS URL instead of silently pointing at a developer machine.

## Release limitations

The payment implementation currently supports only the API's `Stub` payment method. Configure a real payment provider and complete its checkout flow before accepting real payments.
