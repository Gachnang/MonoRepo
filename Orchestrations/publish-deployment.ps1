#Requires -Version 7.0
<#
Builds the self contained deployment artifact of the Aspire app model: the compose file, its environment file and
every service image as a docker loadable archive. Copy the folder to a server and run bash deploy.sh there, neither
.NET nor Aspire is needed on the server.
#>
param(
    # Tag of every built image. `up -d` recreates a service only when its image reference changed, so a reused tag
    # leaves the previous image running: a release passes its version, never the default of the AppHost.
    [Parameter(Mandatory)][string]$ImageTag,
    [string]$OutputPath = (Join-Path $PSScriptRoot '../publish')
)

$ErrorActionPreference = 'Stop'

if (-not (Get-Command aspire -ErrorAction SilentlyContinue)) {
    throw 'The Aspire CLI is required: dotnet tool install -g Aspire.Cli'
}

# The AppHost runs with its own working directory, so the path it gets must be absolute.
$OutputPath = [IO.Path]::GetFullPath($OutputPath)

# Everything below deletes the folder recursively, so it only ever points inside this repository. An artifact for
# another machine is a copy of a folder in here, never a path the caller hands to the publisher.
$RepoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')).TrimEnd('\', '/')
if (-not $OutputPath.StartsWith($RepoRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to recreate $OutputPath, it is outside the repository ($RepoRoot)."
}

# The folder is deleted and rewritten below, so refuse to point it at the source tree.
if (Test-Path (Join-Path $OutputPath 'Gachnang.slnx')) {
    throw "Refusing to recreate $OutputPath, it is the solution directory."
}

# The AppHost reads both keys from its configuration and the CLI lets the AppHost inherit the environment.
$env:deployment__imageOutputPath = Join-Path $OutputPath 'images'
$env:deployment__imageTag = $ImageTag

# A leftover file of an earlier run would ship next to the new one, so a failure to delete is a failure to publish.
if (Test-Path $OutputPath) {
    Remove-Item -Recurse -Force $OutputPath
}
New-Item -ItemType Directory -Force -Path $OutputPath | Out-Null

Push-Location (Join-Path $PSScriptRoot 'Gachnang.Aspire.AppHost')
try {
    aspire do prepare-docker -o $OutputPath --non-interactive --nologo
    if ($LASTEXITCODE -ne 0) {
        throw "aspire do prepare-docker failed with exit code $LASTEXITCODE"
    }
}
finally {
    Pop-Location
    Remove-Item Env:deployment__imageOutputPath, Env:deployment__imageTag -ErrorAction SilentlyContinue
}

Copy-Item (Join-Path $PSScriptRoot 'deploy.sh') $OutputPath

Write-Output "artifact: $OutputPath (images tagged $ImageTag)"
Get-ChildItem -Recurse -File $OutputPath | ForEach-Object { $_.FullName.Substring((Resolve-Path $OutputPath).Path.Length + 1) }
