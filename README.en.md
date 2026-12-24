<p align="center"><img src="docs/icon.png" width="88" alt="GuangJi"></p>
<h1 align="center">GuangJi Wallpaper Journal</h1>
<p align="center"><strong>Save the view on your desktop. Write about the day you saw it in person.</strong></p>
<p align="center"><a href="README.md">简体中文</a>　·　English</p>

<p align="center">
  <a href="https://github.com/WuZiChang/GuangJi/releases/download/v0.2.0-beta/GuangJi-v0.2.0-beta-Windows-x64-unsigned.zip"><strong>Download for Windows ↓</strong></a>　 ·　
  <a href="https://github.com/WuZiChang/GuangJi/releases/tag/v0.2.0-beta">v0.2.0 Beta &amp; checksum</a>　 ·　
  <a href="LICENSE">MIT license</a>
</p>

![The wallpaper gallery shows a sunset over Torres del Paine, six recent wallpapers and the selected photo’s story.](docs/gallery.png)

GuangJi is a free, open-source wallpaper journal for Windows. Press <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>W</kbd> to save your current wallpaper. Later, find it again by searching for a place or a few words from its story.

**The app currently uses Simplified Chinese.** This guide includes the Chinese labels you’ll see on screen.

## From a wish list to a travel journal

Select **想去** to save a destination. When you visit, choose **我来过这里** to add a date, a travel companion and a memory. GuangJi counts the days between saving the wallpaper and visiting the place.

![The journal shows a visit to the Arashiyama bamboo grove in Kyoto, 41 days after saving the wallpaper.](docs/journal.png)

## Explore your map

Open **足迹地图** to filter by country or travel status. Orange pins mark places on your wish list and green pins mark places you’ve visited. Select a photo to revisit the wallpaper.

![A world map with photo pins for six wallpapers across South America, Europe, Asia and Oceania.](docs/places.png)

<sub>Captured in GuangJi v0.2.0 Beta using sample wallpapers, manually placed pins and fictional journal entries.</sub>

## Quick start

Requires **64-bit Windows** and **.NET Framework 4.8**. This portable beta is unsigned. Windows may display an unknown publisher warning.

1. Download the application ZIP ending in `Windows-x64-unsigned.zip` from the [release page](https://github.com/WuZiChang/GuangJi/releases/tag/v0.2.0-beta). Extract the entire archive to a permanent folder and run `光迹·壁纸日记.exe`.
2. Choose **记录当前壁纸** to save the current wallpaper or use the adjacent menu to import a local image. The keyboard shortcut works while GuangJi is running.
3. Edit the location and story in the details panel. Choose **想去** to add the place to your wish list.

**Offline use.** Automatic Bing story and location lookup is on by default. Before saving your first wallpaper, go to **设置 → 壁纸记录** and turn off **自动获取必应图片故事及地点**. Avoid online imports if you want to stay offline.

**Backups and updates.** Your library defaults to `%LOCALAPPDATA%\GuangJiWallpaperJournal`. Export a backup under **设置 → 存储与数据** and quit the previous version before upgrading. Backups may contain private photos, file paths and journal entries.

## Code signing policy

[Signing policy](CODE_SIGNING.md) · [Privacy policy](PRIVACY.md) · [Report an issue](https://github.com/WuZiChang/GuangJi/issues)

The release includes a SHA-256 checksum to verify the download. Keep Windows security features enabled.

<details>
<summary><strong>Build and test from source</strong></summary>

Use Windows PowerShell on x64 Windows with .NET Framework 4.8 and Framework64 MSBuild. The build replaces the executable in the repository root. Tests use isolated libraries.

~~~powershell
powershell.exe -NoProfile -File .\build.ps1
powershell.exe -NoProfile -STA -File .\tools\TestSettings.ps1
powershell.exe -NoProfile -STA -File .\tools\TestImportAndMap.ps1
~~~

The last test regenerates the empty map fixture. Optional tests in `tools` cover country locations (`TestCenters.ps1`), desktop capture (`TestCapture.ps1`) and live Bing lookups (`TestOnline.ps1`). The capture test copies your current wallpaper into a temporary library. Check for leftover images under `obj` if it fails.

</details>

Official releases are free · [MIT license](LICENSE) · [Data sources](数据来源.txt) · [World Atlas license](LICENSE-world-atlas.txt) · [Greeting references](greetings-sources.md)
