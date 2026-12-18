param([string]$Game='C:\Program Files (x86)\Steam\steamapps\common\Kerbal Space Program')
$ErrorActionPreference='Stop'
$refs=@('Assembly-CSharp','UnityEngine','UnityEngine.CoreModule','UnityEngine.IMGUIModule','UnityEngine.InputLegacyModule','UnityEngine.TextRenderingModule','UnityEngine.UI','UnityEngine.AnimationModule')|ForEach-Object {"/reference:$Game\KSP_x64_Data\Managed\$_.dll"}
Push-Location $PSScriptRoot
try{
 & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /codepage:65001 /target:library /out:..\GameData\AutoLabRelay\AutoLabRelay.dll "/reference:$Game\GameData\BackgroundResourceProcessing\Plugins\BackgroundResourceProcessing.dll" $refs Budget.cs Relay.cs Panel.cs
 if($LASTEXITCODE){throw 'Build failed'}
}finally{Pop-Location}

