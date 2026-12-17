$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
[IO.File]::WriteAllBytes("$PWD\Nova.ico",[Convert]::FromBase64String((Get-Content icon.txt -Raw)))
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 /win32icon:Nova.ico /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /out:Nova.exe Nova.cs
if ($LASTEXITCODE) {throw 'Compile failed'}
$p=Start-Process .\Nova.exe -ArgumentList '--test' -Wait -PassThru
if ($p.ExitCode -ne 0) {Get-Content test.log; throw 'Test failed'}
Get-Content test.log
