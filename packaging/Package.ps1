param([switch]$Signed)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
$dir=if($Signed){'signed'}else{'bin/Release'}
$file=Get-Item "$dir/WallpaperJournal.exe"
[xml]$config=Get-Content packaging/SignPath.xml -Raw -Encoding UTF8
$pe=$config.'artifact-configuration'.'zip-file'.'pe-file'
$v=$file.VersionInfo
if($pe.path -cne $file.Name -or $v.ProductName -cne $pe.'product-name' -or $v.ProductVersion -ne $pe.'product-version' -or $v.FileVersion -ne $pe.'file-version' -or $v.OriginalFilename -cne $pe.'original-filename'){throw 'Unexpected PE metadata'}
$sig=Get-AuthenticodeSignature $file.FullName
if($Signed){
 if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.GetNameInfo([Security.Cryptography.X509Certificates.X509NameType]::SimpleName,$false) -ne 'SignPath Foundation'){throw 'Unexpected publisher or invalid signature'}
 if(!(Select-String CODE_SIGNING.md -SimpleMatch 'Free code signing provided by')){throw 'Update signing attribution before release'}
}else{
 if($sig.Status -ne 'NotSigned'){throw 'Unexpected signature'}
}
$stage=New-Item -ItemType Directory -Path ("obj/package-"+[guid]::NewGuid()) -Force
Copy-Item $file.FullName "$stage/光迹·壁纸日记.exe"
Copy-Item LICENSE,LICENSE-world-atlas.txt,数据来源.txt,PRIVACY.md,CODE_SIGNING.md,packaging/使用说明.txt $stage.FullName
New-Item -ItemType Directory dist -Force | Out-Null
$name="GuangJi-v$(([version]$v.FileVersion).ToString(3))-beta-Windows-x64"
if(!$Signed){$name+='-unsigned'}
$zip="dist/$name.zip"
Compress-Archive "$stage/*" $zip -Force
((Get-FileHash $zip).Hash+"  $name.zip") | Set-Content "$zip.sha256" -Encoding ascii
Get-Content "$zip.sha256"
