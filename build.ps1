# Gera dist\JumpIT-Unplugged.exe e dist\JumpIT-Unplugged-Setup.exe
# Precisa do Inno Setup 6 (winget install JRSoftware.InnoSetup). O compilador C# ja vem com o Windows.
$ErrorActionPreference = 'Stop'
$r = $PSScriptRoot; $v = (Get-Content "$r\VERSION" -Raw).Trim()
New-Item -ItemType Directory -Force "$r\dist" | Out-Null
$ver = "$r\dist\versao.cs"
"[assembly: System.Reflection.AssemblyVersion(`"$v`")]`r`n[assembly: System.Reflection.AssemblyInformationalVersion(`"$v`")]" | Set-Content $ver -Encoding utf8
& "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize /codepage:65001 "/win32icon:$r\assets\icon.ico" "/resource:$r\assets\icon.png,icone.png" "/win32manifest:$r\src\app.manifest" /r:System.Management.dll /r:System.ServiceProcess.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll "/out:$r\dist\JumpIT-Unplugged.exe" "$r\src\Unplugged.cs" "$r\src\Tema.cs" "$r\src\Atualizacao.cs" "$r\src\Sobre.cs" $ver
if ($LASTEXITCODE) { throw 'erro ao compilar' }
Remove-Item $ver
$iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe" | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 nao encontrado' }
& $iscc /Qp "/DAppVersion=$v" "$r\installer\instalador.iss"
if ($LASTEXITCODE) { throw 'erro ao gerar o instalador' }
Get-ChildItem "$r\dist" | Select-Object Name, Length