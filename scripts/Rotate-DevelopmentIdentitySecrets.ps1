# Run locally from Developer PowerShell (or paste the body interactively). No credential output.
$ErrorActionPreference = 'Stop'
$api = Join-Path (Get-Location) 'src\SweetCreamAndGrill.API\SweetCreamAndGrill.API.csproj'
if (-not (Test-Path -LiteralPath $api)) { throw 'Start in the sweetcreamandgrill solution directory.' }
$minimumLength = 12 # Match the ASP.NET Core Identity minimum.
$secret = Read-Host "New development admin passphrase ($minimumLength+ characters, upper/lower/digit/symbol)" -AsSecureString
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 32
try {
	$credential = [pscredential]::new('admin@sweetcreamandgrill.com', $secret)
	$p = $credential.GetNetworkCredential().Password
	if ($p.Length -lt $minimumLength -or $p -cnotmatch '[A-Z]' -or $p -cnotmatch '[a-z]' -or $p -notmatch '[0-9]' -or $p -notmatch '[^a-zA-Z0-9]') { throw "Use at least $minimumLength characters with uppercase, lowercase, a digit, and a symbol. No secrets changed." }
	$rng.GetBytes($bytes)
	@{ 'BootstrapAdmin:Password' = $p; 'Jwt:SigningKey' = [Convert]::ToBase64String($bytes) } | ConvertTo-Json -Compress | dotnet user-secrets set --project $api
	if ($LASTEXITCODE -ne 0) { throw 'User Secrets update was not confirmed.' }
	Write-Output 'Development bootstrap password and signing key updated. Restart the development API before verification.'
} finally {
	[Array]::Clear($bytes, 0, $bytes.Length)
	$secret.Dispose(); $rng.Dispose()
	Remove-Variable p,credential,secret,bytes,rng -ErrorAction SilentlyContinue
}
