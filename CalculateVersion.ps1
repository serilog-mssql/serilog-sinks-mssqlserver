[CmdletBinding()]
param ()

$ErrorActionPreference = 'Stop'

$csprojPath = Join-Path $PSScriptRoot 'src/Serilog.Sinks.MSSqlServer/Serilog.Sinks.MSSqlServer.csproj'
[xml]$csproj = Get-Content $csprojPath
$versionPrefix = [string]$csproj.Project.PropertyGroup.VersionPrefix

$branch = @{ $true = $env:GITHUB_REF_NAME; $false = $( git symbolic-ref --short -q HEAD ) }[$env:GITHUB_REF_NAME -ne $NULL]
$revision = @{ $true = "{0:00000}" -f [convert]::ToInt32("0" + $env:GITHUB_RUN_NUMBER, 10); $false = "local" }[$env:GITHUB_RUN_NUMBER -ne $NULL]
$suffix = @{ $true = ""; $false = "$($branch.Substring(0, [math]::Min(10, $branch.Length)))-$revision" }[$branch -ne "dev" -and $revision -ne "local"]

if ($suffix) {
    $version = "$versionPrefix-$suffix"
    $isPrerelease = $true
}
else {
    $version = $versionPrefix
    $isPrerelease = $false
}

if ($env:GITHUB_ENV) {
    "VERSION_PREFIX=$versionPrefix" | Out-File -FilePath $env:GITHUB_ENV -Append -Encoding utf8
    "VERSION=$version" | Out-File -FilePath $env:GITHUB_ENV -Append -Encoding utf8
    "VERSION_SUFFIX=$suffix" | Out-File -FilePath $env:GITHUB_ENV -Append -Encoding utf8
    "IS_PRERELEASE=$($isPrerelease.ToString().ToLower())" | Out-File -FilePath $env:GITHUB_ENV -Append -Encoding utf8
}

[PSCustomObject]@{
    VersionPrefix = $versionPrefix
    Version       = $version
    Suffix        = $suffix
    IsPrerelease  = $isPrerelease
    Branch        = $branch
    Revision      = $revision
}
