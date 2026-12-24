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
function Open-TestWindow {
 $w=New-Object WallpaperJournal.MainWindow
 $null=(New-Object Windows.Interop.WindowInteropHelper($w)).EnsureHandle()
 foreach($method in 'InitializeSettings','LoadRecords'){
  $null=$w.GetType().GetMethod($method,[Reflection.BindingFlags]'NonPublic,Instance').Invoke($w,$null)
 }
 $w.FindName('SettingsNav').IsChecked=$true
 return ,$w
}
[Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new())
[WallpaperJournal.Services.AppStorage]::EnsureCreated()
'{"Tray":false,"Greeting":true,"Enrich":false,"Shortcut":"","Language":"en"}' | Set-Content "$base\settings.json" -Encoding UTF8
$sf=[Reflection.BindingFlags]'NonPublic,Static'
$ins=[Reflection.BindingFlags]'NonPublic,Instance'
$pairType=[WallpaperJournal.Services.BingStories]
$parse=$pairType.GetMethod('Parse',$sf)
function New-Page($id,$title,$body){
 '<i class="bg-img-url" style="background-image:url(/th?id='+$id+'&amp;w=100)"></i><div id="btsl-heading-text"><div id="heading-url">'+$title+'</div></div><span class="btsl-description">'+$body+'</span>'
}
$zh=New-Page 'OBTQ.TestSpot' '山谷日落' '山谷里有一条小溪。'
$en=New-Page 'OBTQ.TestSpot' 'Sunset' 'A stream runs through the valley.'
$pair=$parse.Invoke($null,@('TestSpot',$zh,$en))
if(!$pair){throw 'sample'}
foreach($bad in @($zh,'',$en.Replace('TestSpot','WrongSpot'))){
 if($parse.Invoke($null,@('TestSpot',$zh,$bad))){throw 'unsafe pairing'}
}
foreach($bad in 'https://example.invalid/spotlight?spotlightId=TestSpot','https://www.bing.com/th?id=x','https://www.bing.com/spotlight?spotlightId=abc%2Fx'){
 if($pairType.GetMethod('IdFrom',$sf).Invoke($null,@($bad))){throw 'source validation'}
}
'PASS: same photo, mismatched photos, wrong language, empty HTML, invalid links'
$meta=New-Object WallpaperJournal.Models.WallpaperRecord
$meta.Title='山谷日落';$meta.Story='山谷里有一条小溪。'
$meta.SourceUrl='https://www.bing.com/spotlight?spotlightId=TestSpot'
$row=$repo.ImportImage((Resolve-Path AppIcon-preview.png).Path,0,$meta,$false).Record
$row.Note='笔记保留';$row.Trip=New-Object WallpaperJournal.Models.Visit
$row.Trip.Story='手写日记';$row.Trip.Date='2026-01-01';$row.Trip.Place='京都'
$repo.SaveAll([WallpaperJournal.Models.WallpaperRecord[]]@($row))
$win=Open-TestWindow
$sync=$win.GetType().GetField('storySync',$ins)
if($sync.GetValue($win) -or $win.FindName('SyncStories').IsEnabled){throw 'disabled sync'}
if($row.DisplayStory -ne $row.Story){throw 'offline fallback'}
# Block external traffic inside this isolated test process only.
Add-Type 'using System;using System.Net;public class OfflineProxy:IWebProxy{public static int Calls;public ICredentials Credentials{get;set;}public Uri GetProxy(Uri u){Calls++;return new Uri("http://127.0.0.1:1");}public bool IsBypassed(Uri u){return false;}}'
[Net.WebRequest]::DefaultWebProxy=New-Object OfflineProxy
function Set-Lookup($enabled){
 $cb=$win.FindName("EnrichOption");$cb.IsChecked=$enabled
 $win.GetType().GetMethod('PreferenceChanged',$ins).Invoke($win,@($cb,$null))
}
function Wait-Story {
 $clock=[Diagnostics.Stopwatch]::StartNew()
 while($sync.GetValue($win) -and $clock.Elapsed.TotalSeconds -lt 8){
 $win.Dispatcher.Invoke([action]{},[Windows.Threading.DispatcherPriority]::ContextIdle)
 Start-Sleep -Milliseconds 40
 }
 if($sync.GetValue($win)){throw 'sync timeout'}
}
Set-Lookup $true
Wait-Story
if(![OfflineProxy]::Calls -or !$win.FindName('SyncStories').IsEnabled -or $repo.LoadAll()[0].DisplayStory -ne $meta.Story){throw 'offline retry'}
$requests=[OfflineProxy]::Calls
$win.FindName('SyncStories').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
Wait-Story
if([OfflineProxy]::Calls -le $requests){throw 'retry failed'}
Set-Lookup $false
$requests=[OfflineProxy]::Calls
$win.FindName('LanguageOption').SelectedIndex=1
$win.FindName('LanguageOption').SelectedIndex=2
if($sync.GetValue($win) -or [OfflineProxy]::Calls -ne $requests){throw 'disabled network'}
$win.Close()
'PASS: offline fallback, retry, lookup disabled'
$save=$repo.GetType().GetMethod('StorePair',$ins)
$row.BingPhotoId='wrong'
if($pairType.GetMethod('Matches',$ins).Invoke($pair,@($row.PSObject.BaseObject))){throw 'photo mismatch'}
$row.BingPhotoId=$null
$row.Edited=$true
$repo.SaveAll([WallpaperJournal.Models.WallpaperRecord[]]@($row))
if($save.Invoke($repo,@($row.PSObject.BaseObject,$pair))){throw 'edited'}
$row.Edited=$false
$repo.SaveAll([WallpaperJournal.Models.WallpaperRecord[]]@($row))
$stale=$repo.LoadAll()[0]
if(!$save.Invoke($repo,@($row.PSObject.BaseObject,$pair))){throw 'cache save'}
if(!$save.Invoke($repo,@($stale.PSObject.BaseObject,$pair)) -or !$stale.HasBilingual){throw 'stale window'}
if(!$win.GetType().GetMethod('MatchesSearch',$sf).Invoke($null,@($stale.PSObject.BaseObject,'山谷日落'))){throw 'bilingual search'}
if($row.DisplayTitle -ne 'Sunset' -or $row.DisplayStory -ne $pair.EnglishStory){throw 'English display'}
$win=Open-TestWindow
$win.FindName('LanguageOption').SelectedIndex=1
if($row.DisplayTitle -ne $meta.Title -or $row.DisplayStory -ne $meta.Story){throw 'Chinese display'}
$win.FindName('LanguageOption').SelectedIndex=2
$edit=[WallpaperJournal.InfoEditor]::new($row)
$edit.FindName('TitleInput').Text='私人标题'
$new=$edit.GetType().GetMethod('ReadInfo',$ins).Invoke($edit,$null)
$updated=$win.GetType().GetMethod('SaveInformation',$sf).Invoke($null,@($repo.PSObject.BaseObject,$new))
if($updated.DisplayTitle -ne '私人标题' -or $updated.DisplayStory -ne $pair.EnglishStory -or $updated.Story -ne $meta.Story){throw 'edit title'}
$win.FindName('LanguageOption').SelectedIndex=1
if($updated.DisplayTitle -ne '私人标题' -or $updated.DisplayStory -ne $meta.Story){throw 'custom title changed'}
$win.Close()
[WallpaperJournal.Services.JournalArchive]::Export("$base\demo.zip",$repo)
$env:GUANGJI_DATA_ROOT="$base\restore"
[WallpaperJournal.Services.AppStorage]::EnsureCreated()
if([WallpaperJournal.Services.JournalArchive]::Import("$base\demo.zip",$repo) -ne 1){throw 'restore'}
$restored=$repo.LoadAll()[0]
if(!$restored.HasBilingual -or $restored.Trip.Story -ne '手写日记' -or $restored.Note -ne '笔记保留' -or $restored.DisplayTitle -ne '私人标题'){throw 'archive'}
'PASS: protected edits, localized titles and stories, notes and archive round-trip'
