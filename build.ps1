$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
Add-Type -AssemblyName System.Drawing
function Write-BookIcon($path,[Drawing.Color]$ink){
 $sizes=@(16,20,24,32,48,256);$frames=New-Object Collections.Generic.List[byte[]]
 foreach($n in $sizes){
  $bmp=[Drawing.Bitmap]::new($n,$n,[Drawing.Imaging.PixelFormat]::Format32bppArgb);$g=[Drawing.Graphics]::FromImage($bmp);$g.Clear([Drawing.Color]::Transparent);$g.SmoothingMode='AntiAlias';$g.PixelOffsetMode='HighQuality';$scale=$n/16.0;$g.ScaleTransform($scale,$scale)
  $pen=[Drawing.Pen]::new($ink,1.15);$pen.StartCap='Round';$pen.EndCap='Round';$pen.LineJoin='Round'
  $p=[Drawing.Drawing2D.GraphicsPath]::new();$p.AddArc(3.1,2.2,2.0,2.0,180,90);$p.AddLine(4.1,2.2,12.1,2.2);$p.AddArc(11.1,2.2,2.0,2.0,270,90);$p.AddLine(13.1,3.2,13.1,12.7);$p.AddArc(11.1,11.7,2.0,2.0,0,90);$p.AddLine(12.1,13.7,5.1,13.7);$p.AddArc(3.1,11.7,2.0,2.0,90,90);$p.CloseFigure();$g.DrawPath($pen,$p);$g.DrawLine($pen,5.6,2.4,5.6,13.4);$g.DrawLine($pen,7.1,11.5,11.2,11.5)

  $g.Dispose();$p.Dispose();$pen.Dispose()
  $rect=[Drawing.Rectangle]::new(0,0,$n,$n);$bd=$bmp.LockBits($rect,[Drawing.Imaging.ImageLockMode]::ReadOnly,[Drawing.Imaging.PixelFormat]::Format32bppArgb);$stride=[Math]::Abs($bd.Stride);$bytes=[byte[]]::new($stride*$n);[Runtime.InteropServices.Marshal]::Copy($bd.Scan0,$bytes,0,$bytes.Length);$bmp.UnlockBits($bd);$bmp.Dispose()
  $m=[IO.MemoryStream]::new();$w=[IO.BinaryWriter]::new($m);$w.Write([uint32]40);$w.Write([int]$n);$w.Write([int]($n*2));$w.Write([uint16]1);$w.Write([uint16]32);$w.Write([uint32]0);$w.Write([uint32]($n*$n*4));$w.Write([int]0);$w.Write([int]0);$w.Write([uint32]0);$w.Write([uint32]0)
  for($y=$n-1;$y -ge 0;$y--){$w.Write($bytes,$y*$stride,$n*4)}
  $rowBytes=[int]([Math]::Ceiling($n/32.0))*4;$mask=[byte[]]::new($rowBytes*$n)
  for($y=0;$y -lt $n;$y++){for($x=0;$x -lt $n;$x++){if($bytes[($n-1-$y)*$stride+$x*4+3] -eq 0){$index=$y*$rowBytes+[int]([Math]::Floor($x/8.0));$mask[$index]=[byte]($mask[$index] -bor (128 -shr ($x%8)) )}}}
  $w.Write([byte[]]$mask);$w.Flush();$frames.Add($m.ToArray());$w.Dispose();$m.Dispose()

 }
 $fs=[IO.File]::Create($path);$bw=[IO.BinaryWriter]::new($fs);$bw.Write([uint16]0);$bw.Write([uint16]1);$bw.Write([uint16]$sizes.Count);$offset=6+16*$sizes.Count
 for($i=0;$i -lt $sizes.Count;$i++){$n=$sizes[$i];$b=if($n -eq 256){[byte]0}else{[byte]$n};$bw.Write($b);$bw.Write($b);$bw.Write([byte]0);$bw.Write([byte]0);$bw.Write([uint16]1);$bw.Write([uint16]32);$bw.Write([uint32]$frames[$i].Length);$bw.Write([uint32]$offset);$offset+=$frames[$i].Length}
 foreach($frame in $frames){$bw.Write([byte[]]$frame)};$bw.Dispose();$fs.Dispose()
}
Write-BookIcon "$PSScriptRoot\tray-light.ico" ([Drawing.Color]::FromArgb(255,31,31,31))
Write-BookIcon "$PSScriptRoot\tray-dark.ico" ([Drawing.Color]::FromArgb(255,242,242,242))
Copy-Item -LiteralPath "$PSScriptRoot\tray-light.ico" -Destination "$PSScriptRoot\WordMargin.ico" -Force
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if(!(Test-Path $csc)){$csc="$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe"}
$speech=(Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Speech" -Recurse -Filter System.Speech.dll|Select-Object -First 1).FullName
$vb=(Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\Microsoft.VisualBasic" -Recurse -Filter Microsoft.VisualBasic.dll|Select-Object -First 1).FullName
& $csc /nologo /target:winexe /optimize+ /codepage:65001 /out:WordMargin.exe /win32icon:WordMargin.ico /win32manifest:WordMargin.manifest /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Xml.dll "/r:$speech" "/r:$vb" /resource:starter.tsv,starter /resource:tray-light.ico,tray-light /resource:tray-dark.ico,tray-dark WordMargin.cs
if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
