$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$net="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
& "$net\csc.exe" /nologo /target:winexe /out:TiggoVideo.exe /win32icon:Tiggo.ico /resource:ui.xaml,ui.xaml /resource:public.xml,public.xml /r:$net\WPF\PresentationFramework.dll /r:$net\WPF\PresentationCore.dll /r:$net\WPF\WindowsBase.dll /r:$net\System.Xaml.dll /r:System.IO.Compression.dll *.cs
exit $LASTEXITCODE
