# 构建、测试与打包

## Windows 上构建

在装有 .NET Framework 4.x、Windows PowerShell、System.Speech 和 Microsoft.VisualBasic 的 Windows 上，将源码与词书解压到可写目录。使用系统 .NET Framework C# 编译器，不需要 NuGet、管理员权限或在线恢复依赖。

```powershell
powershell -NoProfile -File .\build.ps1
(Get-Item .\WordMargin.exe).VersionInfo.ProductVersion
```

构建脚本根据矢量路径绘制明暗托盘图标，编译 WinForms 程序，并将 `starter.tsv` 与两个图标嵌入 EXE。CSV 词库是独立文件，按仓库里的相对位置放在 EXE 旁边。若脚本执行受到系统策略限制，先审查脚本并遵守设备的执行策略。不要为了构建更改系统范围的策略。

## 在真实窗口运行隔离测试

```powershell
$qa = Join-Path $env:TEMP ("wordmargin-check-" + [Guid]::NewGuid().ToString("N"))
$p = Start-Process -FilePath ".\WordMargin.exe" -ArgumentList ("--verify `"" + $qa + "`"") -PassThru -Wait
$p.ExitCode
Get-Content (Join-Path $qa "verification.txt")
```

GUI 测试需要已登录、未锁定的 Windows 桌面，它会临时显示测试窗口并生成演示截图。不要在测试时点击测试窗口。测试分支把数据目录改到指定 QA 输出的子目录，不读取用户正式学习进度。完成标准是**退出码 0 且生成了含 PASS 检查项的 verification.txt**，不是仅看见窗口。未测试非 Windows 平台，不提供 macOS/Linux 安装包。

## 生成和校验便携版

```powershell
powershell -NoProfile -File .\package.ps1 -OutDir .\dist
Get-FileHash .\dist\WordMargin-v1.0.0-Windows-portable.zip -Algorithm SHA256
```

打包脚本显式列出可发布的文件，不递归收集整个本机项目。GitHub 自动生成的 Source code 压缩包**没有预编译 EXE**；普通用户请选带 Windows-portable 字样的附件。编译器、时间戳等可能令自行构建的二进制哈希与官方附件不同。