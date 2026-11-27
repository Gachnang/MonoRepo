# Gachnang.Auth.Server

_Razor Pages UI and OpenIddict host of the Auth module_

## Introduction

This project is the runnable Auth server. It is a web host that serves three things at once: the interactive login,
tenant-selection and consent screens (Razor Pages), the OpenIddict protocol endpoints (`/connect/authorize`,
`/connect/token`, `/.well-known/openid-configuration`, ...), and the Auth module's own API endpoints. Everything of
substance lives in [Gachnang.Auth](../../../../Modules/Gachnang.Auth/README.md); this project only wires it together
and provides the pages.

```csharp
builder.AddServiceDefaults();
builder.Services.AddGachnangAuthApi();
builder.Services.AddRazorPages();

app.UseGachnangAuthApi();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapDefaultEndpoints();
```

`MapDefaultEndpoints()` maps `/health` and `/alive` ([Orchestrations - ServiceDefaults](../../../../Orchestrations/README.md#servicedefaults)), which is what the `...__Health` url the AppHost writes for this host as a gateway destination points at.

`AddGachnangAuthApi()` is `AddGachnangCoreApi()` + `AddRefitEndpoints()` + `AddGachnangAuthApplicationContractPrivate()` +
`AddGachnangAuthApplication(true)` - the
`true` turns the scheduler on, so this host is also the Hangfire server that runs the recurring
`OpenIddictCleanupJob` ([Gachnang.Core.Shedulers](../../../../Core/Sources/Gachnang.Core.Shedulers/README.md)).
`MapGachnangAuthApi` maps the generated endpoints and the hand-written connect endpoints
(`MapConnectEndpoints`); the OpenIddict server itself is configured in the Application layer, which deliberately breaks
the layer chain there because OpenIddict needs the `AuthDbContext`.

## Pages

| Page                             | Flow                                                          |
| -------------------------------- | ------------------------------------------------------------- |
| `Index`                          | shows the landing page, otherwise redirects to `/Account/Login` |
| `Account/Login`                  | username + password. Looks the user up with the `OwnedByTenant` filter disabled (a login is not scoped to a tenant yet), then `PasswordSignInAsync`. On `RequiresTwoFactor` it redirects to `LoginWith2fa`, otherwise `RedirectSafely(ReturnUrl)`. |
| `Account/LoginWith2fa`           | second factor - **not functional**: the page declares `@model LoginWith2FaModel`, the abstract base whose `OnGetAsync`/`OnPostAsync` throw `NotImplementedException`, so a `RequiresTwoFactor` login ends in a failed request. The working code is in the generic `LoginWith2FaModel<TUser, TKey>` (strips spaces and dashes from the code, then `TwoFactorAuthenticatorSignInAsync`) and needs a host that binds the page to the closed generic; the `./Lockout` and `./LoginWithRecoveryCode` pages it redirects to do not exist here. |
| `Account/Tenant`                 | the tenant picker. Lists the tenants of the authenticated user and posts the chosen `TenantId`; a service account skips the picker and goes straight back to the authorization request. |
| `Account/Consent`                | consent screen. Resolves the application and its localized display name; `ConsentTypes.Implicit` is approved without asking, and so is `ConsentTypes.External` when a valid permanent `AuthAuthorization` for the requested scopes already exists. On approval it creates a permanent authorization, then sends the user to `Account/Tenant` when no tenant is set, and finally back to `~/connect/authorize` with the original query string. |
| `Account/Logout`                 | `SignOutAsync` and `RedirectSafely`; logging out an already anonymous user is only logged. |
| `Account/AccessDenied`, `Error`, `Privacy` | static pages                                          |
| `Account/ForgotPassword`, `Account/ResetPassword`, `Account/ResetPasswordConfirmation` | placeholders: `ForgotPassword` and `ResetPasswordConfirmation` render an empty page, `ResetPassword` is bound to the abstract `ResetPasswordModel` whose handlers throw `NotImplementedException`, so the password-reset flow is not implemented (the working generic `ResetPasswordModel<TUser, TKey>` is never used). |

All redirects through the flow go via `PageModelExtensions.RedirectSafely`, which falls back to `~/` unless
`Url.IsLocalUrl(returnUrl)` accepts the value - that is the open-redirect guard, so use it instead of `Redirect` in
any new page.

## Protocol endpoints

Configured in `AddGachnangAuthApplication` (see the Auth module README for the model behind the tables):

| Point                     | Setting                                                     |
| ------------------------- | ----------------------------------------------------------- |
| Endpoints                 | `connect/authorize`, `connect/logout` (end session), `connect/introspect`, `connect/token`, `connect/userinfo`, `connect/verify` (end-user verification), `connect/revoke`, `/.well-known/openid-configuration` |
| Flows                     | authorization code + refresh token, `RequireProofKeyForCodeExchange()` - PKCE is mandatory |
| Tokens                    | lifetimes and `Issuer` from `AuthOptions:Token:*`; access token encryption disabled and scope validation disabled so third-party resource servers can read them |
| Certificates              | `AuthOptions:Token:EncryptionCertificatePath`/`SigningCertificatePath` (PFX or plain X.509), development certificates when unset |
| Validation                | `AddValidation().UseLocalServer()`, so the same host validates its own tokens |
| Session cookie            | `ConfigureApplicationCookie`, lifetime `AuthOptions:CookieAuthenticationOptions:ExpireTimeSpanInHours`, sliding expiration on |

## Configuration

| Section                         | Notes                                                     |
| ------------------------------- | --------------------------------------------------------- |
| `AuthOptions:*`                 | identity options (`User`, `Password`), token lifetimes and certificates, cookie lifetime |
| `OpenIddictCleanupJobOptions:*` | cron expression and lifespans of the token/authorization cleanup job |
| `ConnectionStrings:AuthDbContext` | required                                                |
| `ConnectionStrings:Hangfire`    | required, the scheduler is on in this host                |

Identity claim types are remapped to `GachnangClaimTypes` (`UserId`, `UserName`, `Email`, `Role`, `SecurityStamp`) in
the Application layer, and that mapping is what every other service reads through `IAuthenticationState`.

## Running it

The AppHost starts it as `auth-server` after `AuthDbContext`, `Hangfire` and Redis are up, registers it in both
gateways under the route name `Auth` and points Swagger UI at its `/connect/authorize` and `/connect/token`. Standalone:

```powershell
dotnet run --project Clients/Auth/Sources/Gachnang.Auth.Server
```

which listens on `https://localhost:8010` (launch profile). Note that `UseGachnangCoreShedulers()` maps the Hangfire
dashboard with Hangfire's own default `LocalRequestsOnlyAuthorizationFilter` and no application authorization, so only
requests that look local to the host get in - see
[Gachnang.Core.Shedulers - Dashboard](../../../../Core/Sources/Gachnang.Core.Shedulers/README.md#dashboard).

## Used by

[Gachnang.Aspire.AppHost](../../../../Orchestrations/README.md) as `auth-server`; the module `ApiClient` projects of
other modules call it through the gateway.
