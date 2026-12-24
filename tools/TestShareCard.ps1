param([string]$Before,[string]$After,[string]$OutputFolder)
$ErrorActionPreference="Stop"
Set-Location "$PSScriptRoot\.."
$base=Join-Path (Get-Location) ("obj\card-"+[guid]::NewGuid())
$env:GUANGJI_DATA_ROOT=$base
Add-Type -AssemblyName PresentationFramework
$asm=[Reflection.Assembly]::LoadFrom((Resolve-Path "bin\Release\WallpaperJournal.exe"))
[Windows.Application]::ResourceAssembly=$asm
$app=New-Object WallpaperJournal.App
$app.InitializeComponent()
$repo=New-Object WallpaperJournal.Services.WallpaperRepository
[WallpaperJournal.Services.AppStorage]::EnsureCreated()
if(!$Before){$Before=(Resolve-Path AppIcon-preview.png).Path}
if(!$After){$After=(Resolve-Path Map-en.png).Path}
$row=$repo.ImportImage($Before,0,$null,$false).Record
$row.Wanted=$true
$row.CapturedAt=[datetime]'2025-10-12'
$row.Trip=New-Object WallpaperJournal.Models.Visit
$row.Trip.Date='2025-11-22'
$row.Trip.Company='private-companion'
$row.Trip.Photos=@('trip_'+[guid]::NewGuid().ToString('N')+[IO.Path]::GetExtension($After))
Copy-Item $After (Join-Path "$base\Images" $row.Trip.Photos[0])
$repo.SaveAll([WallpaperJournal.Models.WallpaperRecord[]]@($row))
$hash=(Get-FileHash "$base\records.json").Hash
$flags=[Reflection.BindingFlags]'NonPublic,Instance'
function Write-Preview($img,$file){
 $enc=New-Object Windows.Media.Imaging.PngBitmapEncoder
 $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($img))
 $stream=[IO.File]::Create($file)
 try{$enc.Save($stream)}finally{$stream.Close()}
}
foreach($mode in 'zh','en'){
 $prefs=[WallpaperJournal.Services.JournalSettings]::Load()
 $prefs.Shortcut='';$prefs.Enrich=$false;$prefs.Language=$mode;$prefs.Save()
 $w=New-Object WallpaperJournal.MainWindow
 $null=(New-Object Windows.Interop.WindowInteropHelper($w)).EnsureHandle()
 $w.GetType().GetMethod('InitializeSettings',$flags).Invoke($w,$null)
 $row.Trip.Place=if($mode -eq 'zh'){'瑞士 · 格林德瓦'}else{'Grindelwald, Switzerland'}
 $original=if($mode -eq 'zh'){'山脚亮起第一盏灯时，风里有松树的味道。私人日记'}else{'At dusk, the first lights came on in the valley. Private notes'}
 $row.Trip.Story=$original
 $w.GetType().GetField('travelItem',$flags).SetValue($w,$row)
 $w.GetType().GetMethod('ShowTrip',$flags).Invoke($w,$null)
 if($w.FindName('ShareTrip').Visibility -ne 'Visible'){throw 'share action'}
 foreach($n in 41,1,0,-7,1286){
  $card=[WallpaperJournal.ShareCard]::new($row,$row.CapturedAt.AddDays($n),$w.FindName('ThenPhoto').Source,$w.FindName('NowPhoto').Source)
  if($card.FindName('Note').Text -match '私人|Private'){throw 'private text'}
  if(!$card.FindName('Export').IsEnabled){throw "disabled $mode $n"}
  if($n -eq 41){
   $data=[IO.MemoryStream]::new()
   $card.GetType().GetMethod('Encode',$flags).Invoke($card,@($data))
   $data.Position=0
   $frame=[Windows.Media.Imaging.BitmapFrame]::Create($data)
   if($frame.PixelWidth -ne 1440 -or $frame.PixelHeight -ne 1920){throw 'size'}
   if($OutputFolder){
    [IO.File]::WriteAllBytes("$OutputFolder\$mode.png",$data.ToArray())
    Write-Preview ([Windows.Media.Imaging.TransformedBitmap]::new($frame,[Windows.Media.ScaleTransform]::new(.5,.5))) "$OutputFolder\$mode-small.png"
    $v=$card.Content
    $size=[Windows.Size]::new(860,670)
    $v.Measure($size);$v.Arrange([Windows.Rect]::new($size));$v.UpdateLayout()
    $bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new(860,670,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($v);Write-Preview $bmp "$OutputFolder\$mode-ui.png"
   }
   $data.Dispose()
   $card.FindName('Place').Text='XYZ'*100
   if($card.FindName('Export').IsEnabled){throw 'place overflow'}
   $card.FindName('Place').Text='Kyoto'
   $card.FindName('Note').Text='long note '*60
   if($card.FindName('Export').IsEnabled){throw 'note overflow'}
   $card.FindName('Note').Text='new text'
   $prior=$card.FindName('Preview').Source
   $card.FindName('Dates').IsChecked=$false
   if($prior -eq $card.FindName('Preview').Source){throw 'date toggle'}
   $pic=$card.FindName('Preview').Source
   $card.FindName('Second').Value=.9
   if($pic -eq $card.FindName('Preview').Source){throw 'framing'}
   foreach($turn in 1..4){
    $card.GetType().GetMethod('RotateShot',$flags).Invoke($card,@($null,$null))
    if($card.GetType().GetField('rotation',$flags).GetValue($card) -ne (($turn*90)%360)){throw 'rotation'}
   }
   if(!$card.FindName('Export').IsEnabled -or $row.Trip.Story -ne $original){throw 'edit'}
  }
  $card.Close()
 }
 $trip=$row.Trip
 $row.Trip=$null
 $w.GetType().GetMethod('ShowTrip',$flags).Invoke($w,$null)
 if($w.FindName('ShareTrip').Visibility -ne 'Collapsed'){throw 'wish visibility'}
 $row.Trip=$trip
 $w.Close()
 "PASS $mode"
}
if($hash -ne (Get-FileHash "$base\records.json").Hash){throw 'library changed'}
