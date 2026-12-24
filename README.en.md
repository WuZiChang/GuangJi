<p align="center"><img src="docs/icon.png" width="88" alt="GuangJi"></p>
<h1 align="center">GuangJi Wallpaper Journal</h1>
<p align="center"><strong>Save the view on your desktop. Write about the day you saw it in person.</strong></p>
<p align="center"><a href="README.md">简体中文</a>　·　English</p>

<p align="center">
  <a href="https://github.com/WuZiChang/GuangJi/releases/download/v0.4.0-beta/GuangJi-v0.4.0-beta-Windows-x64-unsigned.zip"><strong>Windows ZIP ↓</strong></a> &nbsp;·&nbsp; <a href="https://github.com/WuZiChang/GuangJi/releases/tag/v0.4.0-beta">v0.4.0 Beta &amp; checksum</a>
</p>

![The wallpaper gallery shows a sunset over Torres del Paine, six recent wallpapers and the selected photo’s story.](docs/gallery-en.png)

GuangJi is a free, open-source desktop wallpaper manager and travel journal for Windows. Save a landscape you love, mark it on your travel map and write about the day you finally saw it in person.

## Save Bing wallpapers and Windows Spotlight photos

On Windows 10 or Windows 11, press <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>W</kbd> to save your current desktop wallpaper. To add a Bing daily wallpaper without setting it as your background, open the menu next to **Save wallpaper** and import it using a direct Bing image link.

Later, search your wallpaper collection by place or by a few words from a photo’s story.

**Choose your language** in **Settings → General → Language**. GuangJi follows Windows by default. You can switch between English and Simplified Chinese at any time.

## From a wish list to a travel journal

Select **＋ Wish** to save a destination. When you visit, choose **Log visit** to add a date, a travel companion and a memory. GuangJi counts the days between saving the wallpaper and visiting the place.

![The journal shows a visit to the Arashiyama bamboo grove in Kyoto, 41 days after saving the wallpaper.](docs/journal-en.png)

### From wallpaper to reality

Under **Travel wishes → Visited**, select a visit photo and choose **Share card** to pair it with the original wallpaper. Adjust the framing, rotate the photo, hide dates or edit the location and caption. Save a 1440 × 1920 PNG locally. Your journal stays unchanged and nothing is posted automatically.

## Explore your travel map

Open **Travel map** to filter by country or travel status. Orange pins mark places on your wish list and green pins mark places you’ve visited. Select a photo to revisit the wallpaper.

![A world map with photo pins for six wallpapers across South America, Europe, Asia and Oceania.](docs/places-en.png)

<sub>Captured in GuangJi v0.3.0 Beta using sample wallpapers, manually placed pins and fictional journal entries.</sub>

## Quick start

Requires **64-bit Windows** and **.NET Framework 4.8**. This portable beta is unsigned. Windows may display an unknown publisher warning.

1. Download the application ZIP ending in `Windows-x64-unsigned.zip` from the [release page](https://github.com/WuZiChang/GuangJi/releases/tag/v0.4.0-beta). Extract the entire archive to a permanent folder and run `光迹·壁纸日记.exe`.
2. Choose **Save wallpaper** to save the current wallpaper or use the adjacent menu to import a local image. The keyboard shortcut works while GuangJi is running.
3. Edit the location and story in the details panel. Choose **＋ Wish** to add the place to your wish list.

**Bilingual stories.** GuangJi caches Chinese and English stories when Bing can verify the same image in both languages. To retry older entries, choose **Settings → Wallpapers → Fill missing**. Your edits stay intact. If no match is available, the original story stays visible.

**Offline use.** Automatic Bing story and location lookup is on by default. Before saving your first wallpaper, go to **Settings → Wallpapers** and turn off **Look up stories and places on Bing**. Avoid online imports if you want to stay offline.

**Backups and updates.** Your library defaults to `%LOCALAPPDATA%\GuangJiWallpaperJournal`. Export a backup under **Settings → Storage & data** and quit the previous version before upgrading. Backups may contain private photos, file paths and journal entries.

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
