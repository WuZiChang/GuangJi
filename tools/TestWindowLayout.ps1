$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
$env:GUANGJI_DATA_ROOT=Join-Path "$pwd\obj" ("layout-"+[guid]::NewGuid())
Add-Type -AssemblyName PresentationFramework,System.Windows.Forms
$a=[Reflection.Assembly]::LoadFrom("$pwd\bin\Release\WallpaperJournal.exe")
[Windows.Application]::ResourceAssembly=$a
$app=New-Object WallpaperJournal.App
$app.InitializeComponent()
$app.ShutdownMode='OnExplicitShutdown'
$settings=New-Object WallpaperJournal.Services.JournalSettings
$settings.Shortcut=''
$settings.Enrich=$false
$repo=New-Object WallpaperJournal.Services.WallpaperRepository
[WallpaperJournal.Services.AppStorage]::EnsureCreated()
$row=$repo.ImportImage("$pwd\AppIcon-preview.png",0,$null,$false).Record
$row.Wanted=$true
$row.Trip=New-Object WallpaperJournal.Models.Visit
$row.Trip.Date='2026-11-01'
$row.Trip.Place='Kyoto'
$repo.SaveAll([WallpaperJournal.Models.WallpaperRecord[]]@($row))
function Assert-Layout($win,$parts) {
 $win.Dispatcher.Invoke([action]{},[Windows.Threading.DispatcherPriority]::ContextIdle)
 $win.UpdateLayout()
 $handle=([Windows.Interop.WindowInteropHelper]::new($win)).Handle
 $work=[Windows.Forms.Screen]::FromHandle($handle).WorkingArea
 $client=$win.Content
 $top=$client.PointToScreen([Windows.Point]::new(0,0))
 $bottom=$client.PointToScreen([Windows.Point]::new($client.ActualWidth,$client.ActualHeight))
 if($top.X -lt $work.Left-1 -or $top.Y -lt $work.Top-1 -or $bottom.X -gt $work.Right+1 -or $bottom.Y -gt $work.Bottom+1){throw "Window outside work area: $top - $bottom"}
 foreach($name in $parts) {
  $part=$win.FindName($name)
  if(!$part.IsVisible -or $part.ActualWidth -le 0 -or $part.ActualHeight -le 0){throw "Hidden $name"}
  $p=$part.PointToScreen([Windows.Point]::new(0,0))
  $q=$part.PointToScreen([Windows.Point]::new($part.ActualWidth,$part.ActualHeight))
  if($p.X -lt $top.X-2 -or $p.Y -lt $top.Y-2 -or $q.X -gt $bottom.X+2 -or $q.Y -gt $bottom.Y+2){throw "Clipped $name $p - $q"}
 }
}
foreach($language in 'en','zh'){
 $settings.Language=$language;$settings.Save()
 $w=New-Object WallpaperJournal.MainWindow
 $w.Opacity=0;$w.ShowActivated=$false;$w.ShowInTaskbar=$false
 $w.Show()
 try {
  $start=$w.RenderSize
  foreach($state in 'Normal','Maximized','Normal'){
   $w.WindowState=$state
   Assert-Layout $w @('MaximizeButton','GalleryPage','HeroFrame','RecentItemsScroll')
  }
  if($start -ne $w.RenderSize){throw 'restore'}
  $w.Width=$w.MinWidth;$w.Height=$w.MinHeight
  foreach($page in 'Gallery','Settings','About','Map','Wish'){
   $w.FindName($page+'Nav').IsChecked=$true
   $parts=@('MaximizeButton',($page+'Nav'))
   if($page -eq 'Wish'){$parts+=@('TripActions','ShareTrip','RemoveTrip')}
   Assert-Layout $w $parts
  }
  $img=$w.FindName('ThenPhoto').Source
  $c=[WallpaperJournal.ShareCard]::new($row,[datetime]$row.Trip.Date,$img,$img)
  $c.Opacity=0;$c.ShowActivated=$false;$c.Owner=$w;$c.Show()
  foreach($state in 'Normal','Maximized','Normal','Compact'){
   if($state -eq 'Compact'){$c.Width=$c.MinWidth;$c.Height=$c.MinHeight}else{$c.WindowState=$state}
   Assert-Layout $c @('Preview','Export')
   $v=$c.FindName('Preview')
   if([Math]::Abs($v.ActualWidth-.75*$v.ActualHeight) -gt 1){throw 'preview aspect ratio'}
  }
  $c.Close()
  "PASS $language normal, maximized, restore, compact, travel and share"
 } finally { $w.Close() }
}
