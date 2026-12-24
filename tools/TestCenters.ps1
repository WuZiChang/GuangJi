$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
Add-Type -AssemblyName WindowsBase
$a=[Reflection.Assembly]::LoadFrom("$pwd\bin\Release\WallpaperJournal.exe")
$resolve=$a.GetType('WallpaperJournal.Services.CountryCatalog').GetMethod('Resolve',[Reflection.BindingFlags]'NonPublic,Static')
$rows=Get-Content CountryCenters.tsv -Encoding UTF8
if($rows.Count -ne 108){throw "count"}
foreach($line in $rows){
$n,$lon,$lat=$line.Split("`t")
$r=New-Object WallpaperJournal.Models.WallpaperRecord
$r.CountryOverride=$n
$p=$resolve.Invoke($null,@($r.PSObject.BaseObject)).Place.Position
$x=600+3.24*[double]$lon*[Math]::Cos([double]$lat*[Math]::PI/180*.62)
$y=310-[double]$lat*3.42
if(!$p -or [Math]::Abs($p.X-$x) -gt .001 -or [Math]::Abs($p.Y-$y) -gt .001){throw $n}
}
"108 CENTERS PASS"

