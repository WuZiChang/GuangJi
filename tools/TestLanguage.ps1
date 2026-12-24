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
# Start with an old settings file, without the Language property.
[WallpaperJournal.Services.AppStorage]::EnsureCreated()
'{"Tray":false,"Greeting":true,"Enrich":false,"Shortcut":"","Duplicate":1}' | Set-Content "$base\settings.json" -Encoding UTF8
$row=$repo.ImportImage((Resolve-Path AppIcon-preview.png).Path,0,$null,$false).Record
$row.Title='测试 · Kyoto'
$row.Location='日本'
$row.Note='原文不变'
$row.Wanted=$true
$repo.SaveAll([WallpaperJournal.Models.WallpaperRecord[]]@($row))
$hash=(Get-FileHash "$base\records.json").Hash
function Open-TestWindow {
 $w=New-Object WallpaperJournal.MainWindow
 $null=(New-Object Windows.Interop.WindowInteropHelper($w)).EnsureHandle()
 foreach($method in 'InitializeSettings','LoadRecords'){
  $null=$w.GetType().GetMethod($method,[Reflection.BindingFlags]'NonPublic,Instance').Invoke($w,$null)
 }
 $w.FindName('SettingsNav').IsChecked=$true
 return ,$w
}
$win=Open-TestWindow
$opt=$win.FindName('LanguageOption')
if($opt.SelectedIndex -ne 0){throw 'legacy preferences'}
$system=$win.FindName('SettingsNav').Content
foreach($i in 2,1,0,1,2){
 $opt.SelectedIndex=$i
 $win.FindName('DuplicateOption').SelectedIndex=0
 $win.FindName('DuplicateOption').SelectedIndex=1
 $expected=@($system,'设置','Settings')[$i]
 if($win.FindName('SettingsNav').Content -ne $expected){throw 'live switch'}
 $pref=[WallpaperJournal.Services.JournalSettings]::Load()
 if($pref.Language -ne @('system','zh','en')[$i] -or $pref.Enrich -or !$pref.Greeting -or $pref.Duplicate -ne 1){throw 'preference persistence'}
 foreach($hour in 7,12,16,22){
  $g=[WallpaperJournal.Services.GreetingService]::GetGreeting([datetime]::Today.AddHours($hour))
  if(($g -match '[一-鿿]') -ne ($expected -eq '设置')){throw 'greeting language'}
 }
 foreach($q in 'language','语言'){
  $win.FindName('SettingQuery').Text=$q
  if($win.FindName('NoSettings').Visibility -eq 'Visible'){throw 'language search'}
 }
 $win.FindName('SettingQuery').Clear()
 $win.FindName('MapNav').IsChecked=$true
 $key=if($expected -eq '设置'){'日本'}else{'Japan'}
 if(!$win.FindName('MapCountry').Items.Contains($key)){throw "map country $key"}
 $win.FindName('SettingsNav').IsChecked=$true
}
$win.Close()
$win=Open-TestWindow
if($win.FindName('SettingsNav').Content -ne 'Settings' -or $win.FindName('LanguageOption').SelectedIndex -ne 2){throw 'reopen'}
$win.Close()
if($hash -ne (Get-FileHash "$base\records.json").Hash){throw 'journal changed'}
"PASS: legacy settings, system ($system), EN/ZH, search, map, greetings, reopen, data integrity"
$choose=$asm.GetType('WallpaperJournal.L').GetMethod('UsesEnglish',[Reflection.BindingFlags]'NonPublic,Static')
foreach($case in @(@('system',2052,$false),@('system',1028,$false),@('system',1033,$true),@('system',1041,$true),@('zh',1033,$false),@('en',2052,$true))){
 if($choose.Invoke($null,@($case[0],$case[1])) -ne $case[2]){throw 'system language selection'}
}
"Windows language selection PASS"
