# 在命令行退出旧程序后运行。使用程序目录自带的 Microsoft WebView2 组件。
$ErrorActionPreference='Stop'
$src=$PSScriptRoot
$out=Split-Path -Parent $src
$params=@('/nologo','/target:winexe','/platform:x64','/langversion:5','/optimize+','/codepage:65001','/r:System.Web.Extensions.dll','/r:System.IO.Compression.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll',"/out:$out\Harbor.exe","/r:$out\Microsoft.Web.WebView2.Core.dll","/r:$out\Microsoft.Web.WebView2.WinForms.dll","/resource:$src\town.html,town.html","/win32icon:$src\town.ico","$src\Harbor.cs","$src\Signals.cs","$src\Connect.cs","$src\Consent.cs","$src\CodexReview.cs","$src\Updater.cs")
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" @params
if($LASTEXITCODE -ne 0){throw 'Compile failed'}
