param(
    [Parameter(Mandatory=$true)]
    [string]$Version
)

dotnet pack src/Orbitra.Abstractions -c Release -o artifacts/local-feed /p:Version=$Version
dotnet pack src/Orbitra -c Release -o artifacts/local-feed /p:Version=$Version
dotnet pack src/Orbitra.DependencyInjection.Microsoft -c Release -o artifacts/local-feed /p:Version=$Version