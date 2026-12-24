$ErrorActionPreference="Stop"
Set-Location "$PSScriptRoot\.."
$base = Join-Path (Get-Location) ("obj\test-"+[guid]::NewGuid())
$env:GUANGJI_DATA_ROOT = $base
Add-Type -AssemblyName PresentationFramework
$asm=[Reflection.Assembly]::LoadFrom((Resolve-Path "bin\Release\WallpaperJournal.exe"))
[Windows.Application]::ResourceAssembly=$asm
$app=New-Object WallpaperJournal.App
$app.InitializeComponent()
$repo=New-Object WallpaperJournal.Services.WallpaperRepository
$s=[WallpaperJournal.Services.JournalSettings]::Load();$s.Enrich=$false;$s.Save()
$win=New-Object WallpaperJournal.MainWindow
function Invoke-WindowMethod($name,$arguments){
 $win.GetType().GetMethod($name,[Reflection.BindingFlags]'NonPublic,Instance').Invoke($win,$arguments)
}
$handle=(New-Object Windows.Interop.WindowInteropHelper($win)).EnsureHandle()
Invoke-WindowMethod InitializeSettings
Invoke-WindowMethod LoadRecords
Add-Type 'using System;using System.Runtime.InteropServices;public class Trigger{[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h,int m,IntPtr w,IntPtr l);}'
$f=[Reflection.BindingFlags]'NonPublic,Instance'
if(!$win.GetType().GetField('registered',$f).GetValue($win)){throw 'registration'}
$id=$win.GetType().GetField('shortcutId',$f).GetValue($win)
if(![Trigger]::PostMessage($handle,786,[IntPtr]$id,[IntPtr]0x570003)){throw 'message'}
for($i=0;$i -lt 150;$i++){
$win.Dispatcher.Invoke([action]{},[Windows.Threading.DispatcherPriority]::ContextIdle)
if($repo.LoadAll().Count -eq 1 -and !$win.GetType().GetField('isCapturing',$f).GetValue($win)){break}
Start-Sleep -Milliseconds 60
}
$row=$repo.LoadAll()[0]
if(!$row -or (Get-FileHash $row.ImagePath).Hash -ne (Get-FileHash $row.OriginalPath).Hash){throw 'capture'}
"REGISTER + WM_HOTKEY + CAPTURE PASS"
if($repo.CaptureCurrentWallpaper($false,0).WasCreated){throw 'duplicate'}
$win.Close()
"REPEAT PASS"
if($base.StartsWith((Join-Path $pwd 'obj\test-')) -and $base -match 'test-[a-f0-9-]{36}$' -and (Resolve-Path $base).Path -eq $base){Remove-Item -LiteralPath $base -Recurse -Force}
