param([string]$OutDir = "$PSScriptRoot\dist")
$ErrorActionPreference='Stop'
$archiveName='WordMargin-v1.0.0-Windows-portable.zip'
$dest=[IO.Path]::GetFullPath($OutDir)
[void][IO.Directory]::CreateDirectory($dest)
$zip=Join-Path $dest $archiveName
if(Test-Path -LiteralPath $zip){throw 'Archive already exists; choose an empty output directory.'}
if(!(Test-Path -LiteralPath "$PSScriptRoot\WordMargin.exe")){throw 'Build the executable with build.ps1 first.'}
if((Get-Item -LiteralPath "$PSScriptRoot\WordMargin.exe").VersionInfo.ProductVersion -ne '1.0.0'){throw 'Unexpected executable version.'}
$files=@('WordMargin.exe','README.md','NOTICE.md','CHANGELOG.md','THIRD_PARTY.md','sample.csv','docs/GUIDE.md','docs/BUILD.md','screenshots/card.png','screenshots/plan.png','StudyRoute/Open_General_5000.csv','IELTS_Decks/IELTS_core_252.csv','IELTS_WordAtlas/WordAtlas_IELTS_7298.csv','IELTS_WordAtlas/WordAtlas_IELTS_advanced_3735.csv')
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach($rel in $files){if(!(Test-Path -LiteralPath (Join-Path $PSScriptRoot $rel) -PathType Leaf)){throw "Missing: $rel"}}
$arc=[IO.Compression.ZipFile]::Open($zip,[IO.Compression.ZipArchiveMode]::Create)
try {foreach($rel in $files){[void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($arc,(Join-Path $PSScriptRoot $rel),$rel,[IO.Compression.CompressionLevel]::Optimal)}} finally {$arc.Dispose()}
$hash=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $dest 'SHA256SUMS.txt'),"$hash  $archiveName"+[Environment]::NewLine,[Text.Encoding]::ASCII)
Write-Output "$hash  $archiveName"
