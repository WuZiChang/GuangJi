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
$s=[WallpaperJournal.Services.JournalSettings]::Load()
if(!$s.Enrich -or !$s.Greeting -or $s.Tray){throw "defaults"}
$s.Save()
$s.Enrich=$false
$s.Save()
if([WallpaperJournal.Services.JournalSettings]::Load().Enrich){throw "save"}
[WallpaperJournal.Services.AppStorage]::EnsureCreated()
$r=New-Object WallpaperJournal.Models.WallpaperRecord
$r.Id=[guid]::NewGuid().ToString('N')
$r.FileName="demo.png"
$r.ImagePath=Join-Path $base "Images\demo.png"
Copy-Item AppIcon-preview.png $r.ImagePath
$r.Sha256=(Get-FileHash $r.ImagePath).Hash
$r.Title="测试"
$r.CapturedAt=Get-Date
$r.IsFavorite=$true
$repo.SaveAll([WallpaperJournal.Models.WallpaperRecord[]]@($r))
$zip=Join-Path $base "backup.zip"
[WallpaperJournal.Services.JournalArchive]::Export($zip,$repo)
$repo.SaveAll([WallpaperJournal.Models.WallpaperRecord[]]@())
if([WallpaperJournal.Services.JournalArchive]::Import($zip,$repo) -ne 1){throw "restore"}
if([WallpaperJournal.Services.JournalArchive]::Import($zip,$repo) -ne 0){throw "duplicate"}
$dest=Join-Path $base "new"
[WallpaperJournal.Services.JournalArchive]::CopyLibrary($dest,$repo)
$s.Library=$dest
$s.Save()
$s=[WallpaperJournal.Services.JournalSettings]::Load()
$row=$repo.LoadAll()[0]
if(!$row.IsFavorite -or $row.Title -ne "测试" -or !$row.ImagePath.StartsWith($dest) -or (Get-FileHash $row.ImagePath).Hash -ne $r.Sha256){throw "migration"}
"Storage PASS"
$win=New-Object WallpaperJournal.MainWindow
function Invoke-WindowMethod($name,$arguments){
 $win.GetType().GetMethod($name,[Reflection.BindingFlags]'NonPublic,Instance').Invoke($win,$arguments)
}
$handle=(New-Object Windows.Interop.WindowInteropHelper($win)).EnsureHandle()
Invoke-WindowMethod InitializeSettings
Invoke-WindowMethod LoadRecords
$win.FindName("SettingsNav").IsChecked=$true
$win.FindName("CloseOption").SelectedIndex=1
if(![WallpaperJournal.Services.JournalSettings]::Load().Tray){throw "tray preference"}
$win.FindName("CloseOption").SelectedIndex=0
$win.FindName("GreetingOption").IsChecked=$false
Invoke-WindowMethod PreferenceChanged @($win.FindName("GreetingOption"),$null)
if($win.FindName("GreetingText").Visibility -ne 'Collapsed'){throw "greeting"}
$win.FindName("MapNav").IsChecked=$true
$win.FindName("SettingsNav").IsChecked=$true
if($win.FindName("GalleryPage").Visibility -ne 'Collapsed' -or $win.FindName("MapPage").Visibility -ne 'Collapsed'){throw "navigation"}
$converter=New-Object WallpaperJournal.ThumbnailConverter
$thumb=$converter.Convert($row.ImagePath,$null,$null,$null)
if(!$thumb){throw "thumbnail"}
Invoke-WindowMethod RefreshUsage
"Shortcut "+$win.FindName("ShortcutOption").Content
$win.FindName("GreetingOption").IsChecked=$true
$win.FindName("EnrichOption").IsChecked=$true
Invoke-WindowMethod PreferenceChanged @($win.FindName("EnrichOption"),$null)
$win.FindName("StatusToast").Visibility="Collapsed"
$root=$win.Content
$root.Measure([Windows.Size]::new(1120,700))
$root.Arrange([Windows.Rect]::new(0,0,1120,700))
$root.UpdateLayout()
$render=[Windows.Media.Imaging.RenderTargetBitmap]::new(1120,700,96,96,[Windows.Media.PixelFormats]::Pbgra32)
$render.Render($root)
$png=New-Object Windows.Media.Imaging.PngBitmapEncoder
$png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($render))
$f=[IO.File]::Create((Join-Path (Get-Location) 'obj\settings-preview.png'))
$png.Save($f)
$f.Close()
Invoke-WindowMethod ClearCache @($null,$null)
if(!(Test-Path $row.ImagePath) -or (Get-ChildItem "$dest\Thumbnails" -Filter '*.thumb')){throw "cleanup"}
if ($win.FindName("SettingsPage").ScrollableHeight -gt 0) {throw "settings overflow"}
$win.FindName("CloseOption").SelectedIndex=1
$eventArgs=[ComponentModel.CancelEventArgs]::new()
Invoke-WindowMethod OnClosing @($eventArgs)
$icon=$win.GetType().GetField('tray',[Reflection.BindingFlags]'NonPublic,Instance').GetValue($win)
if(!$eventArgs.Cancel -or !$icon.Visible -or $icon.ContextMenuStrip.Items.Count -ne 3){throw "tray"}
$win.FindName("CloseOption").SelectedIndex=0
$win.Close()
"UI PASS"
