$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
$a=[Reflection.Assembly]::LoadFrom("$pwd\bin\Release\WallpaperJournal.exe")
$b=New-Object WallpaperJournal.Services.BingSpotlightService
$short=New-Object WallpaperJournal.Models.WallpaperRecord
$full=New-Object WallpaperJournal.Models.WallpaperRecord
$url='https://cn.bing.com/spotlight?spotlightId=DS_ShanghaiSkyscrapers'
if($b.TryEnrichFromUrl($short,'https://example.invalid/spotlight?spotlightId=test')){throw 'unexpected host'}
if(!$b.TryEnrichFromUrl($short,$url)){throw $b.LastError}
if(!$b.TryEnrichFromUrl($full,$url+'&q=ShanghaiSkyscrapers&FORM=MC13ER')){throw $b.LastError}
if(!$short.Title -or !$short.Story -or $short.Story -ne $full.Story -or $short.Title -ne $full.Title){throw 'metadata mismatch'}
$f=[Reflection.BindingFlags]'NonPublic,Static'
$html=$b.GetType().GetMethod('DownloadPage',$f).Invoke($null,@($short.SourceUrl))
$photo=$a.GetType('WallpaperJournal.MainWindow').GetMethod('FindBingImage',$f).Invoke($null,@([uri]$short.SourceUrl,$html))
if(!$photo -or $photo.Scheme -ne 'https'){throw 'image link'}
'ONLINE PASS'
