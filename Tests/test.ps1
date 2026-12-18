$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
$exe=Join-Path $env:TEMP ("AutoLabRelay-"+[guid]::NewGuid()+".exe")
try {
 & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /out:$exe Simulation.cs ..\Source\Relay.cs ..\Source\Budget.cs
 if($LASTEXITCODE){throw 'Compile failed'}
 & $exe
 if($LASTEXITCODE){throw 'Test failed'}
}finally{Pop-Location;if(Test-Path -LiteralPath $exe){Remove-Item -LiteralPath $exe}}

