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
$win=New-Object WallpaperJournal.MainWindow
function Invoke-WindowMethod($name,$arguments){
 $win.GetType().GetMethod($name,[Reflection.BindingFlags]'NonPublic,Instance').Invoke($win,$arguments)
}
$handle=(New-Object Windows.Interop.WindowInteropHelper($win)).EnsureHandle()
Invoke-WindowMethod InitializeSettings
Invoke-WindowMethod LoadRecords
$win.FindName("MapNav").IsChecked=$true
$win.FindName("StatusToast").Visibility="Collapsed"
$root=$win.Content
$root.Measure([Windows.Size]::new(1120,820))
$root.Arrange([Windows.Rect]::new(0,0,1120,820))
$root.UpdateLayout()
$render=[Windows.Media.Imaging.RenderTargetBitmap]::new(1120,820,96,96,[Windows.Media.PixelFormats]::Pbgra32)
$render.Render($root)
$png=New-Object Windows.Media.Imaging.PngBitmapEncoder
$png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($render))
$f=[IO.File]::Create((Join-Path (Get-Location) 'docs\map.png'))
$png.Save($f)
$f.Close()
$win.Close()
[WallpaperJournal.Services.AppStorage]::EnsureCreated()
$file=(Resolve-Path 'AppIcon-preview.png').Path
if(!$repo.ImportImage($file,0,$null,$false).WasCreated -or $repo.ImportImage($file,0,$null,$false).WasCreated -or !$repo.ImportImage($file,2,$null,$false).WasCreated -or $repo.LoadAll().Count -ne 2){throw 'duplicate'}
"IMPORT PASS"

