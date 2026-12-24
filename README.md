<p align="center"><img src="docs/icon.png" width="88" alt="光迹"></p>
<h1 align="center">光迹 · 壁纸日记</h1>
<p align="center"><strong>收藏桌面上的风景，写下亲自到访的那一天。</strong><br>
GuangJi Wallpaper Journal</p>
<p align="center">简体中文　·　<a href="README.en.md">English</a></p>

<p align="center">
  <a href="https://github.com/WuZiChang/GuangJi/releases/download/v0.4.0-beta/GuangJi-v0.4.0-beta-Windows-x64-unsigned.zip"><strong>下载 Windows 版 ↓</strong></a> &nbsp;·&nbsp; <a href="https://github.com/WuZiChang/GuangJi/releases/tag/v0.4.0-beta">v0.4.0 Beta · 校验值</a>
</p>

![我的壁纸：正在查看智利百内国家公园的晚霞，下方是来自六个国家的壁纸和图片故事](docs/gallery.png)

光迹是一款免费开源的 Windows 桌面壁纸收藏工具，也是一册旅行日记。收藏一张风景照，把想去的地方标在地图上。等你亲自到访，还能把那天的见闻写在照片旁边。

## 保存必应壁纸和 Windows 聚焦壁纸

在 Windows 10 或 Windows 11 上，遇到喜欢的桌面背景，按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>W</kbd> 就能保存当前壁纸。想收藏一张没有设为桌面背景的必应每日壁纸？打开「记录当前壁纸」旁的下拉菜单，粘贴必应图片直链即可导入。

以后哪怕忘了图片的名字，也能用地点或壁纸故事里的几个字找回它。

**界面语言**　默认跟随 Windows，也可以在「设置 → 基本设置 → 界面语言」中切换简体中文和英文。

## 写旅行日记，从「想去」到「我来过这里」

点一下「想去」，就能把这张壁纸收进旅行心愿。到访后，选「我来过这里」，记下日期、同行人和路上的小事。光迹会算出收藏壁纸后过了多少天才到访。

![旅行心愿：收藏京都岚山竹径壁纸 41 天后，写下到访日期和竹林里的见闻](docs/journal.png)

### 从壁纸到现实

在「旅行心愿 → 已打卡」中选中一张实拍照，点击「分享卡片」，把最初收藏的壁纸和旅行照片放在一起。可以调整取景、旋转实拍照、隐藏日期，或改写卡片上的地点和感想。保存为 1440 × 1920 的 PNG 图片，不改变原日记，也不会自动上传。

## 在旅行足迹地图上重看收藏

在「足迹地图」里按国家或旅行状态筛选。橙色标记是下一站的候选地，绿色标记是已经到过的地方。点开照片，就能回看那张壁纸。

![足迹地图：六张壁纸分布在南美洲、欧洲、亚洲和大洋洲，按旅行状态显示不同颜色](docs/places.png)

<sub>以上为中文版实际运行截图，使用示例壁纸、手动标记和演示日记。</sub>

## 第一次使用

需要 **64 位 Windows** 和 **.NET Framework 4.8**。本版免安装，尚未签名，Windows 可能提示发布者未知。

1. 从[发布页](https://github.com/WuZiChang/GuangJi/releases/tag/v0.4.0-beta)下载名称含 `Windows-x64-unsigned.zip` 的程序包，完整解压到固定目录，运行 `光迹·壁纸日记.exe`。
2. 选择「记录当前壁纸」，或用旁边的下拉菜单导入本地图片。快捷键仅在程序运行时生效，可在设置中修改。
3. 在壁纸详情里编辑地点和故事。想把风景留到下一次旅行，就按「想去」。

**双语故事**　必应中英文介绍能匹配到同一张壁纸时，光迹会将两份内容保存在本地。可在「设置 → 壁纸记录 → 补全历史」中重试。找不到对应介绍时保留原文，手动编辑过的记录会跳过。

**离线使用**　自动补全必应图片故事和地点默认开启。若要离线使用，请在首次记录前到「设置 → 壁纸记录」关闭自动获取，避免使用在线导入。

**备份与升级**　默认资料库在 `%LOCALAPPDATA%\GuangJiWallpaperJournal`。升级前到「设置 → 存储与数据」导出备份并退出旧版。备份可能包含私人照片、文件路径和日记，请勿公开上传。

## Code signing policy

[签名政策与审批责任](CODE_SIGNING.md) · [隐私政策](PRIVACY.md) · [提交问题](https://github.com/WuZiChang/GuangJi/issues)

当前体验版提供 SHA-256 校验文件，可用于检查下载是否完整。请勿关闭系统防护或导入陌生证书。

<details>
<summary><strong>开发者指南 · 从源码构建与测试</strong></summary>

### 本地构建与验证

在装有 .NET Framework 4.8 和 Framework64 MSBuild 的 Windows x64 系统上，在源码目录执行以下命令。构建会更新目录中的同名程序。测试使用独立资料库，第二项测试会重新生成空地图测试截图。

```powershell
powershell.exe -NoProfile -File .\build.ps1
powershell.exe -NoProfile -STA -File .\tools\TestSettings.ps1
powershell.exe -NoProfile -STA -File .\tools\TestImportAndMap.ps1
```

地图数据标注来自 Natural Earth。参见[问候语参考来源](greetings-sources.md)。项目自有代码采用 [MIT 许可](LICENSE)，官方版本永久免费。第三方数据、图片及故事保留原有权利和许可。

### 补充测试

在构建后使用 Windows PowerShell 5.1 单独运行各脚本。下面两项涉及本机桌面或联网，请按需运行。

- `tools/TestCenters.ps1` 核对 108 个国家或地区的内嵌位置。
- `tools/TestCapture.ps1` 注册快捷键并向测试窗口投递 WM_HOTKEY，离线复制当前壁纸到隔离目录，核对哈希与去重。成功后清理本次临时库。失败时请检查 obj 下本次测试目录是否留有图片。
- `tools/TestOnline.ps1` 访问必应公开示例，核对完整链接和短链接的元数据以及图片链接解析。

参见[数据来源](数据来源.txt)与 [world-atlas 许可](LICENSE-world-atlas.txt)。


</details>

官方版本永久免费 · [MIT 许可](LICENSE) · [地图与数据来源](数据来源.txt) · [第三方许可](LICENSE-world-atlas.txt)
