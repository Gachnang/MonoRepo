# Deployment

_How the AppHost is published to a Docker Compose artifact, and how a human runs it on a server without a pipeline_

The AppHost is the deployment definition: `aspire publish` turns its app model into a Docker Compose stack. [publish-deployment.ps1](publish-deployment.ps1) collects the result - compose file, environment files, one image archive per service - into a single folder, and [deploy.sh](deploy.sh) starts that folder on the target machine. The server needs Docker and Compose and nothing else: no .NET, no Aspire, no source code, no pipeline.

Everything that shapes a deployed stack sits behind `if (!builder.ExecutionContext.IsRunMode)` in [Program.cs](Gachnang.Aspire.AppHost/Program.cs) and is written by [WithDockerComposeDeployment](Gachnang.Aspire.AppHost/Extensions/DockerComposeDeploymentExtensions.cs), so `aspire run` and F5 never see it. The images come from the .NET SDK container publish, so the repository holds no Dockerfiles.

## Requirements

| Machine       | Needs                                                                       | Work                             |
| ------------- | --------------------------------------------------------------------------- | -------------------------------- |
| Build machine | .NET SDK of `global.json`, Aspire CLI `17.0`; a Docker or Podman runtime only in [registry mode](#registry-instead-of-archives) | [publish-deployment.ps1](publish-deployment.ps1) |
| Server        | Docker with the Compose v2 plugin                                           | [deploy.sh](deploy.sh)           |

[Registry instead of archives](#registry-instead-of-archives) keeps them off the copy step.

## Deploy

Two rules decide whether this is a deploy or an accident:

- `-ImageTag` MUST name a tag no earlier build used. `up -d` recreates a service only when its image *reference* changed, so a reused tag may leave the previous image running. `latest` is for a throwaway run, not for a release.
- Step 4 is not optional. The artifact carries the [development parameters](README.md#parameters) of the build machine, and a stack deployed without editing them runs on the development passwords.

1. Build the artifact. It recreates the folder from scratch, so nothing of an earlier build survives the copy.

   ```powershell
   ./Orchestrations/publish-deployment.ps1 -ImageTag 1.4.2
   ```

2. Check it before it leaves the machine. The compose file stands on its own: no Aspire, no running stack.

   ```powershell
   docker compose -f publish/docker-compose.yaml --env-file publish/.env.Production config --quiet
   ```

3. Copy the folder to the server. Any transport works, `scp` is one line.

   ```bash
   scp -r publish server:/srv/gachnang/
   ```

4. Replace the values of the build machine in `.env.Production`: the Redis and the SQL Server password, the service-account password, the Swagger OAuth client id and secret, and - unless the stack is reached on `localhost` - `GATEWAYPUBLICBASEURL` and `GATEWAYPRIVATEBASEURL`, the origins a browser uses for the Swagger login and for CORS, plus `KNOWNPROXYNETWORK` if the gateway does not reach the services from Docker's default address pool. [Parameters](README.md#parameters) says what each one feeds. The file holds real credentials and MUST never end up in git.

5. Start the stack.

   ```bash
   cd /srv/gachnang/publish
   bash deploy.sh
   ```

   Run it with `bash`: `./deploy.sh` needs the executable bit, and a folder copied off Windows does not carry it. `deploy.sh` loads every archive in `images/` and runs `docker compose up -d --remove-orphans`; its first argument names another env file, `bash deploy.sh .env.Staging`.

6. Run the probes of [Verifying a deployment](#verifying-a-deployment).

Every Compose call in the artifact folder needs both `-f docker-compose.yaml` and `--env-file .env.Production`. Without the env file the image names resolve to nothing and Compose fails.

## Verifying a deployment

| Probe                                                                | Expected                                                            |
| ---------------------------------------------------------------------- | ------------------------------------------------------------------- |
| `docker compose -f docker-compose.yaml --env-file .env.Production ps -a` | every service `Up`, `auth-migrator-runner` and `create-databases` `Exited (0)` - both may have restarted a few times to get there, see [Databases](#databases) |
| `curl -fsS http://localhost:8080/health` and `:8081/health`          | `200` with `{"status": "Healthy"}` from both gateways               |
| `curl -fsS http://localhost:8081/api/private/url-shortener/short-urls` | `200` with the paged list, routed through the private gateway       |
| `curl -i http://localhost:8080/api/public/auth/users/current`         | `401` with the problem json of the auth server                      |
| `curl -i http://localhost:8080/api/public/auth/nosuchmodule/x`        | `404` with an empty body, from the gateway itself                   |
| `curl -fsS http://localhost:8081/openapi/private-v1.json`            | `200` with the OpenAPI document merged from all private upstreams   |
| `docker logs <gateway container>` with a search for `Reverse proxy routes applied` | the route table the gateway took from the `Routes` of its destinations, one line naming every pattern |
| `docker logs <gateway container>` with a search for `No route of cluster` | every path a module documents that no configured route covers, grouped by the pattern that would - nothing when the configuration is complete |

A gateway routes from its first request: the table comes from its own configuration and no upstream has to be up for it to exist. The documents are read once per destination, to warn about a path no route covers - see [Route validation](../Servers/Gachnang.Gateway.Server/README.md#route-validation). Redis and SQL Server are reachable on the compose network only, no port of theirs is published to the machine.

## Update, roll back, tear down

- Update: build a new tag and repeat [Deploy](#deploy). Compose recreates what changed and keeps the named volumes, so the data survives.
- Roll back: deploy the artifact folder of the previous version again, its archives still carry the previous tags.
- Stop and keep the data: `docker compose -f docker-compose.yaml --env-file .env.Production down`.
- Stop including the Redis and SQL Server data: the same command with `--volumes`. `aspire destroy` on the build machine does the same and is documented as permanent.

## Registry instead of archives

With a registry the build pushes and the server pulls: the artifact keeps the compose file, the env files and `deploy.sh`, but no `images/`, and `deploy.sh` skips its load loop when there is nothing to load.

1. Build and push from the build machine:

   ```powershell
   $env:deployment__registry = 'localhost:5000/gachnang'
   ./Orchestrations/publish-deployment.ps1 -ImageTag 1.4.2
   aspire do push --non-interactive
   ```

2. On the server, log in and start the stack. `up` pulls the images it does not have.

   ```bash
   docker login localhost:5000
   cd /srv/gachnang/publish
   bash deploy.sh
   ```

Registry mode needs a Docker or Podman runtime: the build leaves the archive path, and against a WSLc-only runtime it fails with `CONTAINER2002: Unknown local registry type 'Wslc'. Valid local container registry types are Docker,Podman.`

## Artifact

| File                    | Written by                    | Content                                                            |
| ----------------------- | ----------------------------- | ------------------------------------------------------------------ |
| `docker-compose.yaml`   | `publish-docker`              | The stack, machine independent: every value that may change is a `${VAR}` |
| `.env`                  | `publish-docker`              | Template with empty values, documents every key the stack needs    |
| `.env.Production`       | `prepare-docker`              | Image names, ports and parameter values of the build machine; step 4 replaces them, never commit it |
| `images/<resource>.tar` | `build-<resource>`            | `docker load` archive of one service, tagged `<resource>:<imageTag>` |
| `deploy.sh`             | copied from [deploy.sh](deploy.sh) | Loads the archives, then `up -d --remove-orphans`              |

The default output path `publish` under the repository root is gitignored (`publish/` in `.gitignore`), together with `aspire-output/`, the default of `deployment:imageOutputPath`. The script deletes and rewrites that folder, so it refuses an `-OutputPath` outside the repository: shipping to another machine is a copy of a folder in here, never a path handed to the publisher.

## Configuration

`WithDockerComposeDeployment` reads three optional keys through normal configuration, in the environment form `deployment__<key>`:

| Key                        | Default                                  | Effect                                                            |
| -------------------------- | ---------------------------------------- | ----------------------------------------------------------------- |
| `deployment:imageTag`      | `latest`                                 | Tag of the built images, of the archives, and of what the compose file asks for |
| `deployment:imageOutputPath` | `aspire-output/images` under the AppHost | Where the image archives are written                              |
| `deployment:registry`      | empty                                    | Empty writes archives, a value such as `localhost:5000/gachnang` pushes instead |

[publish-deployment.ps1](publish-deployment.ps1) passes the first two from its own `-ImageTag` and `-OutputPath` parameters and the third from the process environment. `-ImageTag` is required: the `latest` default of the AppHost applies only to a direct `aspire` call.

## The stack

| Service                  | Image                                                | Host port        | Restart          | Role                                                     |
| ------------------------ | ---------------------------------------------------- | ---------------- | ---------------- | -------------------------------------------------------- |
| `gateway-server-public`  | built                                                | `8080`           | `unless-stopped` | Public audience entry point                              |
| `gateway-server-private` | built                                                | `8081`           | `unless-stopped` | Private audience entry point                             |
| `auth-server`            | built                                                | none             | `unless-stopped` | Identity, OpenIddict, Auth schema                        |
| `urlshortener-server`    | built                                                | none             | `unless-stopped` | UrlShortener module                                      |
| `auth-migrator-runner`   | built                                                | none             | `on-failure:20`  | One-shot Auth schema and data migrations; the auth server starts only after it exits 0 |
| `create-databases`       | `mcr.microsoft.com/mssql/server:2022-latest`         | none             | `on-failure:30`  | One-shot that creates every declared database            |
| `mssql`                  | `mcr.microsoft.com/mssql/server:2022-latest`         | none             | `unless-stopped` | Persistence                                              |
| `redis`                  | `docker.io/library/redis:8.10`                       | none             | `unless-stopped` | Cache                                                    |
| `docker-dashboard`       | `mcr.microsoft.com/aspire/nightly/dashboard:17.0`    | `127.0.0.1:8888` | `always`         | Aspire dashboard, on the machine itself only             |

Every service listens on container port `8080`, published as `<RESOURCE>_PORT` in `.env.Production`, and all of them sit on the `aspire` bridge network of the compose project. Only the two gateways and the loopback dashboard are reachable from outside the machine.

Every container runs in `Europe/Zurich`. Redis and SQL Server carry it from the AppHost as in development; the application images come from the SDK container publish and have no timezone of their own, unlike the Dockerfiles they replaced, so `ConfigureImages` sets `TZ` on them. Without it the logs and the Hangfire schedules of the auth server run UTC.

The compose file names no project, so Docker prefixes the project with the folder it sits in: the `publish` folder gives the network `publish_aspire` and the volumes `publish_Gachnang.Aspire.redis.DataVolume` and `publish_Gachnang.Aspire.mssql.DataVolume`. The declared volume names `Gachnang.Aspire.redis.DataVolume` and `Gachnang.Aspire.mssql.DataVolume` therefore never share data with a development container of the same Docker host, and two folders of the same name run two independent stacks.

## How it works

### Pipeline

`aspire deploy` is one pipeline over the steps `aspire do` exposes individually, and `aspire deploy --list-steps` prints the graph. The steps of this AppHost:

| Step                       | Work                                                            |
| -------------------------- | --------------------------------------------------------------- |
| `process-parameters`       | Resolves the parameters from `aspire secret` and configuration   |
| `build-<resource>`         | .NET SDK container publish of that project, `linux-x64`, no daemon needed |
| `publish-docker`           | Writes `docker-compose.yaml`                                     |
| `prepare-docker`           | Writes `.env.Production`, depends on `publish` and `build`       |
| `push-<resource>`          | Pushes the image, used in registry mode only                     |
| `docker-compose-up-docker` | Runs the stack right here, what `aspire deploy` ends with        |
| `docker-compose-down-docker`, `destroy-compose-docker`, `destroy` | Teardown, `destroy` removes the volumes too |

A resource that is not reachable from a compute environment gets no `build-` step, and without a compute environment `aspire publish` runs green and writes nothing - no folder, no manifest. That is why `AddDockerComposeEnvironment` lives in `AddEntryPoints`, behind the run-mode check, and not in the dev model.

### Images

`AddDotnetProject` resources publish their image with the .NET SDK: `dotnet publish` produces it, no Dockerfile and no daemon. Left to itself the image is named after the resource with the tag `aspire-deploy-<timestamp>`, which is no release identity, so `ConfigureImages` sets `WithRemoteImageTag(imageTag)` for every built resource. Two destinations exist:

- `ContainerImageDestination.Archive` through `WithContainerBuildOptions` writes a `docker load`-able tar and needs no daemon at all.
- `AddContainerRegistry` plus `WithContainerRegistry` pushes instead.

Redis and SQL Server are pulled, so their image names stay untouched, and `create-databases` reuses the SQL Server image.

### Addresses

TLS ends in front of the stack and the containers answer plain http, so `WithPlainHttpProxyTargets` rewrites the `https` addresses the development model wrote into the gateway configuration to `http`. `WithExternalHttpEndpoints` alone yields a random host port, so `WithComposeHostPort` rewrites `service.Ports` to the fixed values, and pins the dashboard to `127.0.0.1` because it serves logs, environment values and resource details unauthenticated.

A browser reaches only the two gateways, and only the private one routes `/connect`, so `ConfigureBrowserOrigins` replaces the auth server address the development model wrote into `OpenApiOption__OAuth__AuthorizationUrl` and `OpenApiOption__OAuth__TokenUrl` with `GatewayPrivateBaseUrl`, and writes the Swagger redirect uris of both gateways from `GatewayPublicBaseUrl` and `GatewayPrivateBaseUrl`.

The same method writes the values Production refuses to start without: both base urls as the `CorsOption__Origins` of the api hosts - the gateways are the only origins a browser calls them from - and `ProxyOption__KnownProxies__0` from the `KnownProxyNetwork` parameter, defaulting to `172.16.0.0/12`, the pool Docker allocates the compose network the gateway reaches the services through. A Docker host that also runs foreign containers pins the aspire network to its own subnet and narrows `KnownProxyNetwork` to it.

### Databases

`AddDatabase` only tells Aspire about a database in development, the compose publisher ships the SQL Server container alone. `AddDatabases` therefore adds a `create-databases` one-shot that runs `sqlcmd` out of the server image itself, with idempotent `IF DB_ID(...) IS NULL CREATE DATABASE` statements, and every service that reads a database gets `depends_on: create-databases: service_completed_successfully`.

Nothing in that chain waits for readiness, so both one-shots retry instead, and `on-failure` counts attempts, not minutes: Docker doubles the delay per attempt starting at 100 ms and caps it at one minute, so ten attempts span roughly 100 s and thirty roughly 20 min. Compose starts `create-databases` the moment the SQL Server *container* is up, and 30 attempts outlast its first-boot setup, or the databases never exist and nothing downstream ever starts. `auth-migrator-runner` writes the Auth *schema* itself (EF migrations first, then the data) and `auth-server` is ordered behind it (`depends_on: auth-migrator-runner: service_completed_successfully`), so no server answers against an unmigrated database. A failed run exits non-zero and keeps the server waiting; `on-failure:20` - roughly ten minutes - is the bounded retry around the whole job for a cold SQL Server, the runner's own `DbContextMigrationOption:RetryMigration` is `false` so it never spins in-process. Its migrations skip what is already applied, so starting over is safe.

### Names

Compose names the services after the resources, so a cross-resource reference resolves to that hostname (`Server=mssql,1433`) and the deployed stack is address-identical to the development model. A project resource is referenced through `${<RESOURCE>_IMAGE}` and `${<RESOURCE>_PORT}`, a parameter through its name in screaming snake case, all filled by `prepare-docker` into `.env.Production`.

### Rules to keep

- `ContainerBuildOptionsCallbackContext.LocalImageTag` MUST equal the `WithRemoteImageTag` value. Nothing reconciles them, and with only the remote tag set the archive comes out `latest` while the compose file asks for the real tag - `up` then wants an image that was never built.
- The image of `create-databases` MUST stay the image `mssql` runs on, or the one-shot pays for a second multi-gigabyte image. Both are `mcr.microsoft.com/mssql/server:2022-latest` today; check it on an Aspire upgrade.
- `composeService.ContainerName = null` for deployment MUST stay. The development `WithContainerName` collides with the container of the same Docker host, and a fixed name pins the stack to one copy per machine.
- `AddDockerComposeEnvironment` MUST stay reachable from every resource that has to ship, or `aspire publish` writes nothing for it.
- A destination `Routes` pattern is used exactly as written, and it IS the route table: the audience split hangs on it alone, so a pattern naming `/api/private/...` in the destination of the public gateway is routed there too. Write `{apiAudience}` and let `WithReferenceToGateways` replace it per gateway.
- The gateway derives nothing: every prefix - the api prefix of a module, the `/s/{shortenedUrl}` redirect of the UrlShortener, the `/.well-known/` discovery of the auth server - has to be a `Routes` pattern of its destination or it is not routed at all. The validation names what is missing with the pattern to add, see [Route validation](../Servers/Gachnang.Gateway.Server/README.md#route-validation).
- A resource that really needs a Dockerfile opts in with `PublishAsDockerFile` plus `AddDockerfileBuilder`. Nothing does today.

## Known limits

| Limit                                        | What you see                                                    | Closes it                                                       |
| -------------------------------------------- | --------------------------------------------------------------- | --------------------------------------------------------------- |
| Swagger login needs TLS in front             | The uris now name the configured origins, but OpenIddict still refuses non-HTTPS with `ID2083`, so a stack without a TLS-terminating proxy cannot complete the login flow, and origins left at the `https://localhost:8080` and `https://localhost:8081` defaults are unreachable from another machine | Put TLS in front of the gateways, set `GATEWAYPUBLICBASEURL` and `GATEWAYPRIVATEBASEURL` to that `https` origin, then re-run `auth-migrator-runner`, which writes the uris into the database |
| `.env.Production` carries the development values | A stack deployed without step 4 runs on the development passwords, and the `sa` password of `create-databases` shows in `docker inspect` | Per environment env files kept outside the artifact, or a secret store the server reads |
| No compose `healthcheck` is emitted          | `depends_on` comes out as `service_started`, so Compose orders process starts, not readiness, and the two one-shots of [Databases](#databases) run against a server that is not ready yet | Health checks per service, which turn those retries into `service_healthy` gates, or accept that a one-shot starts before the server is ready and has to retry |
| ASP.NET DataProtection keys live in the container | Cookies and antiforgery tokens die with the container and are not shared between instances, warned about in the auth and gateway logs | A shared key ring: `PersistKeysToFileSystem` on a volume, or Redis |
| Only configured routes are routed            | A path whose prefix no `Routes` pattern of its destination names answers `404` at the gateway, among them the module's own `/openapi` list url | Name the prefix in the `routes:` of `WithReferenceToGateways`; the validator log names the pattern for every path a module documents without one; see [Gachnang.Gateway.Server](../Servers/Gachnang.Gateway.Server/README.md#how-the-routes-get-there) |
| The dashboard image is a nightly repository behind a stable version | `mcr.microsoft.com/aspire/nightly/dashboard:17.0` can move under a fixed version number | Pin the image, or drop the dashboard from the stack |

## Sources

[Orchestrations/README.md](README.md) covers the development model, [Gachnang.Gateway.Server](../Servers/Gachnang.Gateway.Server/README.md) the route table the gateway builds from the module documents.

Verified with Aspire CLI `17.0.0`, Docker `29.9.2`, Windows with git bash: the archive path - [publish-deployment.ps1](publish-deployment.ps1), [deploy.sh](deploy.sh) and every probe above - end to end. Not verified: `aspire destroy`, a remote `DOCKER_HOST`, and registry mode against anything but a `registry:2` on `localhost:5000`, where the push and the catalog were checked but `.env.Production` was not.

Primary Aspire sources, through the local CLI - `aspire docs get <slug>` prints the page, [aspire.dev](https://aspire.dev/) hosts them: `deploy-to-docker-compose`, `docker-integration`, `docker-compose-to-aspire-apphost-reference`, `container-registry-configuration`, `external-parameters`, `migrate-dotnet-project-resource`, plus the `--help` and `--list-steps` output of `aspire publish`, `aspire do`, `aspire deploy` and `aspire destroy`.
