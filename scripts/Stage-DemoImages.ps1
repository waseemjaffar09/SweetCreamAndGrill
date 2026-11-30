# Read-only with respect to the database and source directory. One approved public URL per line.
[CmdletBinding(SupportsShouldProcess)]
param([Parameter(Mandatory)][string]$ApprovedReferences,
	  [string]$Root = (Join-Path $env:LOCALAPPDATA 'SweetCreamAndGrill\images'))
$ErrorActionPreference = 'Stop'
$dest = Join-Path (Split-Path $PSScriptRoot) 'DeploymentImages'
$pattern = '^[0-9a-f]{32}-(?:category|logo|banner|product(?:-thumb)?)\.webp\z'
function Assert-NotLink($item) {
	if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Refusing a linked file or directory.' }
}
function Assert-DirectoryChain($path) {
	for ($d = [IO.DirectoryInfo]::new($path); $d; $d = $d.Parent) { Assert-NotLink $d }
}
$Root = (Resolve-Path -LiteralPath $Root).ProviderPath
Assert-DirectoryChain $Root
Assert-DirectoryChain $dest
$files = @(Get-ChildItem -LiteralPath $Root -File -Force | Where-Object { $_.Name -cmatch $pattern })
$names = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($url in (Get-Content -LiteralPath $ApprovedReferences)) {
	if ([string]::IsNullOrWhiteSpace($url)) { continue }
	if (!$url.StartsWith('/api/media/', [StringComparison]::Ordinal)) { throw 'Non-managed reference (possibly absolute, localhost, or a placeholder); review it outside the approved list.' }
	$name = $url.Substring(11)
	if ($name -cnotmatch $pattern) { throw 'Invalid filename, path or case in approved media list.' }
	[void]$names.Add($name)
	if ($name.EndsWith('-product.webp')) { [void]$names.Add($name.Replace('-product.webp','-product-thumb.webp')) }
}
if (!$names.Count) { throw 'No approved managed references.' }
$missing = @($names | Where-Object { $files.Name -cnotcontains $_ })
Write-Output "Managed root: $Root; managed files found: $($files.Count); required: $($names.Count); missing: $($missing.Count)"
if ($missing.Count) { $missing | Write-Output; throw 'Missing or case-mismatched files. Nothing copied.' }
foreach ($item in (Get-ChildItem -LiteralPath $dest -Force)) {
	Assert-NotLink $item
	if ($item.Name -cne 'README.md' -and (!$names.Contains($item.Name) -or $item.PSIsContainer)) { throw 'Unexpected item in DeploymentImages; review before packaging.' }
}
foreach ($name in $names) {
	$src = Get-Item -LiteralPath (Join-Path $Root $name)
	Assert-NotLink $src
	$header = New-Object byte[] 12
	$stream = $src.OpenRead()
	try { $n = $stream.Read($header,0,12) } finally { $stream.Dispose() }
	if ($n -ne 12 -or [Text.Encoding]::ASCII.GetString($header,0,4) -cne 'RIFF' -or [Text.Encoding]::ASCII.GetString($header,8,4) -cne 'WEBP') { throw "Not a WebP: $name" }
}
$count = 0
foreach ($name in $names) {
	if ($PSCmdlet.ShouldProcess($name,'Stage approved WebP')) {
		$source = Join-Path $Root $name
		$target = Join-Path $dest $name
		Copy-Item -LiteralPath $source -Destination $target
		if ((Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $target).Hash) { throw "Copy mismatch: $name" }
		$count++
	}
}
Write-Output "Images copied and hash-checked: $count"
