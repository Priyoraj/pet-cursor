# Builds Pet Cursor and its installer with the C# compiler that is part of Windows. Nothing has to be installed or downloaded.
#
#   powershell -ExecutionPolicy Bypass -File build.ps1
#
# With a code-signing certificate in your Windows certificate store, both files are signed as well,
# so Windows knows who made them:
#
#   powershell -ExecutionPolicy Bypass -File build.ps1 -Certificate <thumbprint>
param([string]$Certificate = '', [string]$Timestamp = 'http://timestamp.digicert.com')

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$net = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $net 'csc.exe'
if (-not (Test-Path $csc)) { throw 'The .NET Framework 4.8 is missing. It is part of every Windows 10 and 11.' }
$refs = 'WPF\PresentationCore.dll', 'WPF\PresentationFramework.dll', 'WPF\WindowsBase.dll', 'System.Xaml.dll', 'WPF\UIAutomationTypes.dll', 'System.Windows.Forms.dll', 'System.Drawing.dll' | ForEach-Object { '/r:' + (Join-Path $net $_) }
$common = @('/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/warn:3', "/win32icon:$root\src\app.ico", "/win32manifest:$root\src\app.manifest", "/resource:$root\src\app.ico,app.ico") + $refs
$source = (Get-ChildItem "$root\src\*.cs").FullName

function Complete-Program([string]$file) {
    if ($LASTEXITCODE -ne 0) { throw "$file did not compile." }
    if ($Certificate) {
        $c = Get-ChildItem Cert:\CurrentUser\My, Cert:\LocalMachine\My -CodeSigningCert | Where-Object Thumbprint -eq $Certificate | Select-Object -First 1
        if (-not $c) { throw "There is no code-signing certificate $Certificate in the certificate store." }
        $s = Set-AuthenticodeSignature -FilePath $file -Certificate $c -HashAlgorithm SHA256 -TimestampServer $Timestamp
        if ($s.Status -ne 'Valid') { throw "Signing failed: $($s.StatusMessage)" }
    }
    'Built {0} ({1:N0} KB{2})' -f $file, ((Get-Item $file).Length / 1KB), $(if ($Certificate) { ', signed' })
}

$app = Join-Path $root 'PetCursor.exe'
& $csc $common "/out:$app" /main:PetCursor.App $source
Complete-Program $app

# the installer carries the program inside itself
$setup = Join-Path $root 'PetCursorSetup.exe'
& $csc $common "/out:$setup" /define:SETUP /main:PetCursor.Setup "/resource:$app,PetCursor.exe" $source "$root\installer\Setup.cs"
Complete-Program $setup
