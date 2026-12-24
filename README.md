# 光迹 · 壁纸日记 | GuangJi Wallpaper Journal

A free, open-source Windows app for saving desktop wallpapers, writing a journal and mapping places you want to visit.

[下载体验版 · Download](https://github.com/WuZiChang/GuangJi/releases/latest) · [MIT](LICENSE) · [Code signing policy](CODE_SIGNING.md)

把 Windows 桌面上偶遇的风景收藏起来，记下故事，再把想去的地方放到地图上。

**0.2.0 Beta · Windows x64 · .NET Framework 4.8**

## 从一张壁纸开始

1. 解压体验包，运行「光迹·壁纸日记.exe」。本版未签名。
2. 在「我的壁纸」点击「记录当前壁纸」，也可以从旁边的菜单导入本地图片。程序运行时可按 **Ctrl + Alt + W** 快速记录。
3. 补充地点和日记，在「旅行心愿」整理目的地，在「足迹地图」按国家或状态筛选记录。

![足迹地图首次打开时的界面](docs/map.png)

## Code signing policy

当前体验版未签名。请先查看[签名规则及审批责任](CODE_SIGNING.md)和[隐私说明](PRIVACY.md)。校验值只用于核对文件完整性。

## 数据与隐私

默认目录为 `%LOCALAPPDATA%\GuangJiWallpaperJournal`。可在设置中迁移资料库、导出和导入备份。更新前先备份并退出旧版。请勿公开包含个人照片、路径和日记的备份。

默认开启必应故事和地点补全，可能访问必应服务。需要离线记录时，请先在设置中关闭该选项。

## 本地构建与验证

在装有 .NET Framework 4.8 和 Framework64 MSBuild 的 Windows x64 系统上，在源码目录执行以下命令。构建会更新目录中的同名程序。测试使用独立资料库，第二项测试会重新生成地图截图。

```powershell
powershell.exe -NoProfile -File .\build.ps1
powershell.exe -NoProfile -STA -File .\tools\TestSettings.ps1
powershell.exe -NoProfile -STA -File .\tools\TestImportAndMap.ps1
```

地图数据标注来自 Natural Earth。参见[问候语参考来源](greetings-sources.md)。项目自有代码采用 [MIT 许可](LICENSE)，官方版本永久免费。第三方数据、图片及故事保留原有权利和许可。

## 补充测试

在构建后使用 Windows PowerShell 5.1 单独运行各脚本。下面两项涉及本机桌面或联网，请按需运行。

- `tools/TestCenters.ps1` 核对 108 个国家或地区的内嵌位置。
- `tools/TestCapture.ps1` 注册快捷键并向测试窗口投递 WM_HOTKEY，离线复制当前壁纸到隔离目录，核对哈希与去重。成功后清理本次临时库。失败时请检查 obj 下本次测试目录是否留有图片。
- `tools/TestOnline.ps1` 访问必应公开示例，核对完整链接和短链接的元数据以及图片链接解析。

参见[数据来源](数据来源.txt)与 [world-atlas 许可](LICENSE-world-atlas.txt)。

