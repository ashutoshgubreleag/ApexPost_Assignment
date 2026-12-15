# Sends the Week 6 security tests (docs/week6/BURP-TESTS.md) through Burp's proxy, so each one appears in
# Proxy > HTTP history. Localhost only. Start the API with a one-minute token lifetime first (see BURP-TESTS.md).
# B07c (the real partner key) is left out on purpose so the key never appears in a screenshot.
param([string]$Proxy = 'http://127.0.0.1:8080', [string]$Evidence)
$ErrorActionPreference = 'Stop'
$api = 'https://localhost:7153'
$admin = 'https://localhost:7119'
$tmp = Join-Path $env:TEMP 'apexpost-burp-body.json'

function Get-Token($id, $role) {
    Set-Content $tmp "{`"courierId`":`"$id`",`"role`":`"$role`"}" -Encoding ascii
    (curl.exe -sk "$api/dev/token" -H 'Content-Type: application/json' --data-binary "@$tmp" | ConvertFrom-Json).accessToken
}

function Send-Test($id, $expected, $method, $url, $token, $body, $extra) {
    $out = "$tmp.out"
    $a = @('-sk', '-i', '-o', $out, '-w', '%{http_code}', '-X', $method, $url, '-H', "X-Test-Id: $id")
    if ($Proxy) { $a += @('-x', $Proxy) }
    if ($token) { $a += @('-H', "Authorization: Bearer $token") }
    if ($extra) { $a += @('-H', $extra) }
    if ($body) {
        Set-Content $tmp $body -Encoding ascii
        $a += @('-H', 'Content-Type: application/json', '--data-binary', "@$tmp")
    }
    $got = & curl.exe @a
    '{0,-5} expected {1}  got {2}  {3} {4}' -f $id, $expected, $got, $method, ($url -replace 'https://localhost:\d+', '')
    if ($Evidence) {
        # Exchange as sent and received, with tokens and cookie values removed.
        $lines = @("=== $id  expected $expected, got $got", "$method $url", "X-Test-Id: $id")
        if ($token) { $lines += 'Authorization: Bearer <token removed>' }
        if ($extra) { $lines += $extra }
        if ($body) { $lines += @('Content-Type: application/json', '', $body) }
        $response = (Get-Content $out -Raw) -replace '(?im)^(Set-Cookie: [^=]+=)[^;]+', '$1<removed>'
        Add-Content $Evidence ($lines + @('', '--- response', $response.TrimEnd(), '')) -Encoding utf8
    }
}

$courier = Get-Token 'C-1001' 'Courier'
$adminToken = Get-Token 'admin-1' 'Admin'
$list = "$api/api/v2/shipments"
$one = "$list/APX-90000002"
$login = "$api/api/auth/token"
$badLogin = '{"email":"admin@apexpost.local","password":"wrong"}'

# Remove the XSS test shipment left by an earlier run (not through Burp).
curl.exe -sk -o NUL -X DELETE "$list/APX-90000010" -H "Authorization: Bearer $adminToken"

$parts = $courier.Split('.')
$payload = $parts[1].Replace('-', '+').Replace('_', '/')
$payload += '=' * ((4 - $payload.Length % 4) % 4)
$json = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($payload)).Replace('"Courier"', '"Admin"')
$forged = $parts[0] + '.' + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($json)).TrimEnd('=').Replace('+', '-').Replace('/', '_') + '.' + $parts[2]
$tampered = $parts[0] + '.' + $parts[1] + '.' + $parts[2].Substring(0, $parts[2].Length - 5) + 'AAAAA'

Send-Test B01 401 GET $list
Send-Test B02 401 GET $list $tampered
Send-Test B04 401 DELETE $one $forged
Send-Test B05 401 POST $login $null $badLogin
Send-Test B07a 401 GET "$api/api/v2/partner/shipments/APX-90000002"
Send-Test B07b 401 GET "$api/api/v2/partner/shipments/APX-90000002" $null $null 'X-Api-Key: wrong-key'
Send-Test B08 403 GET "$one/scans" $courier
Send-Test B09 403 POST "$one/scans" $courier '{"scans":[{"scanId":"3f2b7c1a-9d4e-4a51-8b0f-6c2d1e9a7b10","scanType":"Arrived","location":"Depot","scannedAtUtc":"2026-12-01T10:00:00Z","courierId":"C-2002"}]}'
Send-Test B10 403 DELETE $one $courier
Send-Test B11 201 POST $list $adminToken '{"trackingNumber":"APX-90000010","recipientName":"<script>alert(1)</script>","recipientPhone":"0400 000 000","address":"1 Test Street","city":"Sampleton","weightKg":1}'
Send-Test B12 200 GET "$list`?city=%27%20OR%201%3D1--" $adminToken
Send-Test B13 200 GET "$list`?city=%27%3B%20DROP%20TABLE%20TrackedShipments%3B--" $adminToken
Send-Test B14 200 GET $list $adminToken
Send-Test B15 200 GET "$admin/login"

Write-Host 'Waiting 100 seconds so the courier token expires...'
Start-Sleep 100
Send-Test B03 401 GET $list $courier
1..6 | ForEach-Object { Send-Test "B06.$_" $(if ($_ -eq 6) { 429 } else { 401 }) POST $login $null $badLogin }
Remove-Item $tmp, "$tmp.out" -ErrorAction SilentlyContinue
