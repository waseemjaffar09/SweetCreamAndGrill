# Read-only identity check through the normal local HTTPS login API. No token output.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$email = 'admin@sweetcreamandgrill.com'
$secret = Read-Host 'Development administrator password' -AsSecureString
$client = $null
$response = $null
$content = $null
try {
	Add-Type -AssemblyName System.Net.Http
	$handler = [System.Net.Http.HttpClientHandler]::new()
	$handler.AllowAutoRedirect = $false
	$handler.UseProxy = $false
	$handler.UseCookies = $false
	$client = [System.Net.Http.HttpClient]::new($handler)
	$client.Timeout = [TimeSpan]::FromSeconds(15)
	$credential = [pscredential]::new($email, $secret)
	$json = @{ email = $email; password = $credential.GetNetworkCredential().Password } | ConvertTo-Json -Compress
	$content = [System.Net.Http.StringContent]::new($json, [Text.Encoding]::UTF8, 'application/json')
	$response = $client.PostAsync('https://localhost:7170/api/v1/auth/login', $content).GetAwaiter().GetResult()
	if (-not $response.IsSuccessStatusCode) { throw "Login not verified (HTTP $([int]$response.StatusCode))." }
	$session = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json
	if ($session.user.email -ne $email -or $session.user.isActive -ne $true -or $session.user.roles -notcontains 'Admin') { throw 'Login response does not confirm the expected active administrator.' }
	Write-Output "Verified: $email (active, Admin)."
} finally {
	$json = $null; $session = $null; $credential = $null
	if ($response) { $response.Dispose() }; if ($content) { $content.Dispose() }; if ($client) { $client.Dispose() }; $secret.Dispose()
}
