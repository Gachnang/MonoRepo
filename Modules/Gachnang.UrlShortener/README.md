# Gachnang.UrlShortener

_Turns long URLs into short, stable links_

## Introduction

The **Gachnang.UrlShortener** module stores long URLs and hands out a short code for each of them.
`GET /s/{shortenedUrl}` resolves the code and answers with a `302` redirect to the stored long URL; the private
audience manages the entries through CRUD endpoints.

The short code is not random: it is the entity id encoded in base62 (`Application/Helpers/Base62.cs`, alphabet
`0-9A-Za-z`). A code therefore never collides with another, decoding a code gives the id back directly, and the
redirect lookup does not need an index scan on the code column. Resolving an unknown or malformed code returns the
same `404`, so the endpoint cannot be used to probe which ids exist.

The id only exists after the insert, so a create writes the row with a reserved placeholder code - `_` plus hex,
never decodable, never equal to a base62 code - and replaces it with the real code in the update that follows. The
placeholder takes no code slot, so overlapping creates cannot collide on `IX_ShortUrls_ShortenedUrl`; the window in
which a row shows the placeholder ends with the second commit of the same call.

Neither the entities nor the tables carry a module prefix; isolation comes from living in the module's own SQL schema
`UrlShortener`, so it can share the `Gachnang` database with other modules.

### Notes

- There is no `XManager`: [ShortUrlService](Sources/Gachnang.UrlShortener.Application/ShortUrls/ShortUrlService.cs)
  holds the business logic directly, the "only the service" case of
  [CONVENTION.md#service-versus-manager-implementation](../../CONVENTION.md#service-versus-manager-implementation).
- `IShortUrlServicePublic` is the read side (by id, by code, max concurrency token) and is mapped for **both**
  audiences; `IShortUrlServicePrivate : IShortUrlServicePublic` adds list, create, update and delete, private only.
- `ShortUrl` carries no owner and no tenant by decision - see [Access rights](#access-rights). The soft-delete filter
  is the only query filter that applies to it, so every caller of the private audience sees every row of the table.
- `UpdateAsync` compares `ConcurrencyToken` against the value sent in the DTO and answers
  `ConcurrencyProblem` when they differ; the endpoints expose the same token as `ETag`
  ([CODE-STYLE.md](../../CODE-STYLE.md) links to the ETag helper in
  [Gachnang.Core.Api](../../Core/Sources/Gachnang.Core.Api/README.md)).
- A deleted entry keeps its short code: the unique index is not filtered on `IsDeleted`, so the code stays reserved.

## Access rights

There is no ownership by decision: the code is the capability, `GET /s/{code}` stays resolvable for anyone who holds
the link. Management is gated by rights instead, seeded through the Auth migrator in
[20261202_UrlShortenerRights.cs](../Gachnang.Auth/Sources/Gachnang.Auth.Migrator/AuthMigrations/20261202_UrlShortenerRights.cs):

| Right                                            | Role of the seed           |
| ------------------------------------------------ | -------------------------- |
| `Gachnang.UrlShortener.Private.ShortUrls.Read`   | `UrlShortenerPrivateRead`  |
| `Gachnang.UrlShortener.Private.ShortUrls.Create` | `UrlShortenerPrivateWrite` |
| `Gachnang.UrlShortener.Private.ShortUrls.Update` | `UrlShortenerPrivateWrite` |
| `Gachnang.UrlShortener.Private.ShortUrls.Delete` | `UrlShortenerPrivateWrite` |

`UrlShortenerPrivateWrite` inherits `UrlShortenerPrivateRead`. The seed grants neither role to any user; assigning
them happens through the administration. The seed reruns on every runner start, so revoking a seeded right from
these roles is reverted by the next run.

`ShortUrlService` does not check the seeded rights yet: it does not inject `IAuthenticationState` and its methods do
not call `ValidateRightAsync`. The public Auth client registers the current-user rights contract, and
`AuthenticationState` caches successful results until the JWT expires, but the Auth API client has no caller-token
authentication or propagation yet, so over HTTP the rights call arrives anonymous (401). Wiring the four `ShortUrls.*`
checks into `GetPagedListAsync`, `CreateAsync`, `UpdateAsync` and `DeleteAsync`, and implementing Auth client
authentication, are both open TODOs. Until then, the audience gate is the only wall of the management endpoints. Rights
stay out of the JWT; it carries the user's roles and the auth rights service resolves the effective set.

## Tables and relationships

- `ShortUrl` (table `UrlShortener.ShortUrls`): `Name` (3-128), `LongUrl` (max 2048), `ShortenedUrl` (max 12, unique,
  base62 of `Id`), plus the audit columns (`CreationTime`/`CreatorId`, `LastModificationTime`/`LastModifierId`,
  `IsDeleted`/`DeletionTime`/`DeleterId`) and `ConcurrencyToken` (`bigint`, not a SQL `rowversion`: default
  `DATEDIFF_BIG(MICROSECOND, '2002-06-13', SYSUTCDATETIME())`, indexed as `IX_ShortUrls_ConcurrencyToken`).
- `ShortUrlHistoryEntry` (table `UrlShortener.ShortUrlsHistoryEntries`): written by the `IDatabaseTriggerForHasHistory`
  trigger (`ShortUrl : IHasHistory<ShortUrlId>`),
  one row per change with `PreviousValues` and the `TraceId`/`SpanId`/`ParentId` of the request that caused it.

### Entity relationships diagram (textual)

- `ShortUrl` ⬄ `ShortUrlsHistoryEntries` (cascade delete)

## Endpoints

| Method | Route                                             | Audience     | Service method           |
| ------ | ------------------------------------------------- | ------------ | ------------------------ |
| GET    | `/s/{shortenedUrl}` (302, hand-mapped by `MapShortUrlRedirect`) | public, private | `GetByShortenedUrlAsync` |
| GET    | `/api/{apiAudience:apiAudience}/url-shortener/short-urls` | private | `GetPagedListAsync`      |
| POST   | `/api/{apiAudience:apiAudience}/url-shortener/short-urls` | private | `CreateAsync`            |
| GET    | `.../short-urls/{shortUrlId}`                     | public, private | `GetByIdAsync`       |
| GET    | `.../short-urls/by-shortened-url/{shortenedUrl}`  | public, private | `GetByShortenedUrlAsync` |
| GET    | `.../short-urls/max-concurrency-token`            | public, private | `GetMaxConcurrencyTokenAsync` |
| POST   | `.../short-urls/{shortUrlId}`                     | private      | `UpdateAsync`            |
| DELETE | `.../short-urls/{shortUrlId}`                     | private      | `DeleteAsync`            |

`GET /s/{shortenedUrl}` is mapped by hand in `MapShortUrlRedirect` because it lives at the root of the host instead
of under `/api/{apiAudience:apiAudience}`; everything else comes from `[EndpointForRefit<IShortUrlServicePrivate>]`.

## Layers

| Layer            | Project                                                                 | Notes                                                              |
| ---------------- | ----------------------------------------------------------------------- | ------------------------------------------------------------------ |
| Domain.Shared    | [Domain.Shared.Public](Sources/Gachnang.UrlShortener.Domain.Shared.Public) | `IShortUrl`, `IShortUrlFull`, `ShortUrlId`, `ShortUrlConsts`, `ShortUrlRequest`; no private half |
| Domain           | [Domain](Sources/Gachnang.UrlShortener.Domain)                             | `ShortUrl`, `IShortUrlRepository`, `IUrlShortenerUnitOfWork`       |
| Application      | [Application](Sources/Gachnang.UrlShortener.Application)                   | `ShortUrlService`, `ShortUrlMapper`, `ShortUrlMeter`, `Base62`     |
| Application.Contract | [Public](Sources/Gachnang.UrlShortener.Application.Contract.Public) / [Private](Sources/Gachnang.UrlShortener.Application.Contract.Private) | `IShortUrlServicePublic` / `IShortUrlServicePrivate` (the Refit contract and the service interface in one), DTOs |
| Api              | [Api](Sources/Gachnang.UrlShortener.Api)                                   | `ShortUrlEndpoints`, redirect endpoint, DI wiring                  |
| ApiClient        | [Public](Sources/Gachnang.UrlShortener.ApiClient.Public) / [Private](Sources/Gachnang.UrlShortener.ApiClient.Private) | Refit clients for other modules and tests                          |
| Persistence      | [Persistence](Sources/Gachnang.UrlShortener.Persistence)                   | `UrlShortenerDbContext` (schema `UrlShortener`), `UrlShortenerUnitOfWork`, `ShortUrlRepository`, migrations |

The layer rules are in [CONVENTION.md#layer-structures](../../CONVENTION.md#layer-structures); the module registration
chain (`AddGachnangUrlShortenerApi`, `UseGachnangUrlShortenerApi`) is the reference example in
[Gachnang.Core.Api](../../Core/Sources/Gachnang.Core.Api/README.md).

## TODOs

- [ ] Check the seeded rights in `ShortUrlService`: `GetPagedListAsync`, `CreateAsync`, `UpdateAsync` and
  `DeleteAsync` must call `_authenticationState.ValidateRightAsync` with their `ShortUrls.*` right. The service does
  not inject `IAuthenticationState` or call the checks yet, and the public Auth client still needs caller-token
  authentication before remote right checks can succeed - see [Access rights](#access-rights) and
  [Gachnang.Auth](../Gachnang.Auth/README.md).
- [ ] No use of the cache infrastructure ([Gachnang.Core.Application](../../Core/Sources/Gachnang.Core.Application/README.md))
  although redirect resolution is a read-only hot path.
