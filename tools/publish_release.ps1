param([string]$Tag = 'v0.1.0')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$zip = Join-Path $root 'GrandLineArena-Windows.zip'
if (-not (Test-Path -LiteralPath $zip)) { throw "Missing game ZIP: $zip" }

$credentialInput = [string]::Join([Environment]::NewLine, @('protocol=https', 'host=github.com', '', ''))
$credentialLines = $credentialInput | git credential fill
$tokenLine = $credentialLines | Where-Object { $_ -like 'password=*' } | Select-Object -First 1
if (-not $tokenLine) { throw 'GitHub credential is unavailable.' }
$token = $tokenLine.Substring(9)
$headers = @{
    Authorization = "Bearer $token"
    Accept = 'application/vnd.github+json'
    'X-GitHub-Api-Version' = '2022-11-28'
    'User-Agent' = 'GrandLineArenaRelease'
}
$api = 'https://api.github.com/repos/Nishanth401/grand-line-arena'
try {
    $release = Invoke-RestMethod -Uri "$api/releases/tags/$Tag" -Headers $headers
} catch {
    if ($_.Exception.Response.StatusCode.value__ -ne 404) { throw }
    $body = @{
        tag_name = $Tag
        target_commitish = 'main'
        name = 'Grand Line Arena — Windows v0.1'
        body = "Download GrandLineArena-Windows.zip, extract it, and double-click Play.cmd. Windows 64-bit. This is an unofficial fan prototype."
        draft = $false
        prerelease = $false
    } | ConvertTo-Json
    $release = Invoke-RestMethod -Method Post -Uri "$api/releases" -Headers $headers -ContentType 'application/json' -Body $body
}
$assetName = [IO.Path]::GetFileName($zip)
$existing = @($release.assets | Where-Object { $_.name -eq $assetName })
if ($existing.Count -eq 0) {
    $uploadBase = $release.upload_url.Split('{')[0]
    $uploadUri = $uploadBase + '?name=' + [uri]::EscapeDataString($assetName)
    $asset = Invoke-RestMethod -Method Post -Uri $uploadUri -Headers $headers -ContentType 'application/zip' -InFile $zip -TimeoutSec 900
} else {
    $asset = $existing[0]
}
Write-Output "Release=$($release.html_url)"
Write-Output "Download=$($asset.browser_download_url)"
Write-Output "AssetBytes=$($asset.size)"
