# Runs a full SonarQube analysis with OpenCover coverage.
# Needs SonarQube on http://localhost:9000, SQL Server LocalDB (integration tests) and $env:SONAR_TOKEN.
param(
    [string]$Version = 'week6',
    [string]$HostUrl = 'http://localhost:9000',
    [string]$ProjectKey = 'apexpost'
)
$ErrorActionPreference = 'Stop'
if (-not $env:SONAR_TOKEN) { throw 'Set $env:SONAR_TOKEN first (SonarQube > My Account > Security).' }
if (-not (Get-Command dotnet-sonarscanner -ErrorAction SilentlyContinue)) {
    dotnet tool install --global dotnet-sonarscanner
}
Get-ChildItem -Recurse -Directory -Filter TestResults | Remove-Item -Recurse -Force

dotnet sonarscanner begin /k:"$ProjectKey" /n:"$ProjectKey" /v:"$Version" /d:sonar.host.url="$HostUrl" /d:sonar.token="$env:SONAR_TOKEN" `
    /d:sonar.cs.opencover.reportsPaths="**/TestResults/**/coverage.opencover.xml" `
    /d:sonar.exclusions="**/Migrations/**,**/Generated/**,**/wwwroot/lib/**"
dotnet build ApexPost.slnx --no-incremental
dotnet test ApexPost.slnx --no-build --collect "XPlat Code Coverage" -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Format=opencover
dotnet sonarscanner end /d:sonar.token="$env:SONAR_TOKEN"
