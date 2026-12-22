# Makes the APK that people install: builds it, signs it with our own key, and checks the result.
#
#   powershell -ExecutionPolicy Bypass -File mobile\scripts\build-release.ps1
#
# The first run makes the key. It asks for the key's password, which is never shown, saved, or written on a command line.
param(
  # Outside the repo. Whoever has this file and its password can publish an "update" of Aklena.
  [string]$KeyStore = (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'aklena-key\aklena.jks'),
  [string]$OutFolder = (Join-Path $PSScriptRoot '..\..\deploy.local'),
  [securestring]$Password
)
$ErrorActionPreference = 'Stop'
$alias = 'aklena'
$mobile = Split-Path $PSScriptRoot

function Assert-Ok([string]$what) { if ($LASTEXITCODE -ne 0) { throw "$what failed (exit code $LASTEXITCODE)." } }

function Read-Password([string]$prompt) {
  $typed = Read-Host $prompt -AsSecureString
  if ((ConvertTo-Text $typed) -notmatch '^[\x21-\x7e]{8,}$') { throw 'At least 8 characters: English letters, numbers and signs, without spaces.' }
  $typed
}

function ConvertTo-Text([securestring]$secret) { [Net.NetworkCredential]::new('', $secret).Password }

# The tools read the password from the environment, where other users cannot see it, and only while they run.
function Invoke-WithPassword([scriptblock]$tool) {
  $env:AKLENA_KEY_PASSWORD = ConvertTo-Text $Password
  try { & $tool } finally { Remove-Item Env:\AKLENA_KEY_PASSWORD }
}

# --- Tools
foreach ($name in 'JAVA_HOME', 'ANDROID_HOME') {
  if (-not [Environment]::GetEnvironmentVariable($name)) {
    $saved = [Environment]::GetEnvironmentVariable($name, 'User')
    if (-not $saved) { $saved = [Environment]::GetEnvironmentVariable($name, 'Machine') }
    if (-not $saved) { throw "$name is not set. See mobile/README.md." }
    [Environment]::SetEnvironmentVariable($name, $saved)
  }
}
$keytool = Join-Path $env:JAVA_HOME 'bin\keytool.exe'
$buildTools = Get-ChildItem (Join-Path $env:ANDROID_HOME 'build-tools') -Directory | Sort-Object { [version]($_.Name -replace '[^\d.].*') } | Select-Object -Last 1
$apksigner = Join-Path $buildTools.FullName 'apksigner.bat'

# --- The key
if (Test-Path $KeyStore) {
  if (-not $Password) { $Password = Read-Password 'Password of the key' }
} else {
  Write-Host "There is no key yet. A new one will be made: $KeyStore"
  Write-Host 'Keep its password: without it, or without the file, the app can never be updated.' -ForegroundColor Yellow
  if (-not $Password) {
    $Password = Read-Password 'New password (8 or more)'
    if ((ConvertTo-Text $Password) -cne (ConvertTo-Text (Read-Password 'The same password again'))) { throw 'The two passwords are different. Run it again.' }
  }
  New-Item -ItemType Directory -Force (Split-Path $KeyStore) | Out-Null
  Invoke-WithPassword {
    & $keytool -genkeypair -keystore $KeyStore -storetype PKCS12 -alias $alias -keyalg RSA -keysize 4096 -validity 10950 -dname 'CN=Aklena' -storepass:env AKLENA_KEY_PASSWORD
    Assert-Ok 'Making the key'
  }
}
# Before the long build: a wrong password should not cost ten minutes.
Invoke-WithPassword {
  & $keytool -list -keystore $KeyStore -alias $alias -storepass:env AKLENA_KEY_PASSWORD | Out-Null
  Assert-Ok 'Opening the key (wrong password?)'
}

# --- The build. Phones are ARM; x86 is only for emulators.
Push-Location (Join-Path $mobile 'android')
try {
  # --rerun makes the JavaScript again: Gradle does not notice when only the addresses in .env.production changed.
  & .\gradlew.bat app:createBundleReleaseJsAndAssets --rerun app:assembleRelease '-PreactNativeArchitectures=arm64-v8a,armeabi-v7a' --max-workers=3 --no-daemon --console=plain
  Assert-Ok 'The build'
} finally { Pop-Location }
$built = Join-Path $mobile 'android\app\build\outputs\apk\release'
$version = (Get-Content (Join-Path $built 'output-metadata.json') -Raw | ConvertFrom-Json).elements[0]

# --- Signing replaces the debug signature that Gradle put on it.
New-Item -ItemType Directory -Force $OutFolder | Out-Null
$apk = Join-Path (Resolve-Path $OutFolder) "aklena-$($version.versionName)-$($version.versionCode).apk"
Invoke-WithPassword {
  & $apksigner sign --ks $KeyStore --ks-key-alias $alias --ks-pass env:AKLENA_KEY_PASSWORD --v4-signing-enabled false --out $apk (Join-Path $built 'app-release.apk')
  Assert-Ok 'Signing'
}

# --- Checks
$certificate = & $apksigner verify --print-certs $apk
Assert-Ok 'Checking the signature'
if (($certificate -join "`n") -notmatch 'DN: CN=Aklena') { throw 'The APK is not signed with our key.' }

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($apk)
try {
  $reader = [IO.StreamReader]::new($zip.GetEntry('assets/index.android.bundle').Open(), [Text.Encoding]::GetEncoding(28591))
  $code = $reader.ReadToEnd()
  $reader.Dispose()
} finally { $zip.Dispose() }
foreach ($line in Get-Content (Join-Path $mobile '.env.production') | Where-Object { $_ -match '^EXPO_PUBLIC_\w+=' }) {
  $address = $line.Split('=', 2)[1].Trim()
  if (-not $code.Contains($address)) { throw "The address $address is not in the APK." }
}

Write-Host ''
Write-Host 'The APK is ready:' -ForegroundColor Green
Write-Host "  $apk ($([math]::Round((Get-Item $apk).Length / 1MB)) MB, version $($version.versionName), code $($version.versionCode))"
Write-Host "  SHA-256 of the file: $((Get-FileHash $apk -Algorithm SHA256).Hash)"
Write-Host "  $($certificate | Select-String 'SHA-256' | Select-Object -First 1)"
Write-Host "Keep a second copy of the key somewhere else: $KeyStore" -ForegroundColor Yellow
