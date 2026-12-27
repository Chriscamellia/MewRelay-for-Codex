#requires -Version 5.1
# Run from a trusted source checkout. Include the matching SHA256SUMS.txt and .sig beside the download.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^v[1-9]\d{0,3}\.\d{1,4}\.\d{1,4}(-background\.1)?$')][string]$Tag,
    [string]$Directory = (Join-Path (Split-Path -Parent $PSScriptRoot) 'dist')
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$root=(Get-Item -LiteralPath $Directory).FullName
$pin=Join-Path (Split-Path -Parent $PSScriptRoot) 'src\LicensePins.cs'
$public=[Text.RegularExpressions.Regex]::Match([IO.File]::ReadAllText($pin),'const string Release="([a-zA-Z0-9_-]{512})"')
if(-not $public.Success){throw 'Missing trusted verification key.'}
$modulus=$public.Groups[1].Value.Replace('-','+').Replace('_','/')
$list=Join-Path $root 'SHA256SUMS.txt'
$sig=$list+'.sig'
if((Get-Item -LiteralPath $list).Length -gt 16384 -or (Get-Item -LiteralPath $sig).Length -gt 1024){throw 'Invalid manifest size.'}
$data=[IO.File]::ReadAllBytes($list)
$sha=[Security.Cryptography.SHA256]::Create()
try{$digest=[BitConverter]::ToString($sha.ComputeHash($data)).Replace('-','').ToLowerInvariant()}finally{$sha.Dispose()}
$signature=[Convert]::FromBase64String([IO.File]::ReadAllText($sig).Trim())
$rsa=[Security.Cryptography.RSA]::Create()
try{
    $params=New-Object System.Security.Cryptography.RSAParameters
    $params.Modulus=[Convert]::FromBase64String($modulus)
    $params.Exponent=[byte[]](1,0,1)
    $rsa.ImportParameters($params)
    $message=[Text.Encoding]::ASCII.GetBytes("MRU2|$Tag|$digest")
    if(-not $rsa.VerifyData($message,$signature,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)){throw 'This release signature is invalid.'}
}finally{$rsa.Dispose()}
$names=if($Tag.EndsWith('-background.1')){@('MewRelay-Background-Setup-x64.exe')}else{@('MewRelay-Setup-x64.exe','MewRelay-windows-x64.zip')}
$found=0
foreach($name in $names){
    $path=Join-Path $root $name
    if(-not (Test-Path -LiteralPath $path -PathType Leaf)){continue}
    $sum=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
    $expected=$sum+'  '+$name
    if(([Text.Encoding]::ASCII.GetString($data) -split '\r?\n') -cnotcontains $expected){throw "Checksum mismatch for $name"}
    Write-Output "PASS $Tag  $name"
    $found++
}
if($found -eq 0){throw 'No matching package found in the release folder.'}
