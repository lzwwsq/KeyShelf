# KeyShelf · 密钥架

一款面向个人的 Windows API 密钥管理器。按供应商整理多个账号的密钥，常用项目可以置顶，密钥和 Base URL 可以分别复制。

![KeyShelf 界面，使用虚构数据](preview.png)

## 从源码运行

准备 Windows 10 或 11 和 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)，在 PowerShell 中运行以下命令。

```powershell
git clone https://github.com/lzwwsq/KeyShelf.git
cd KeyShelf
dotnet run -c Release
```

需要生成可执行文件时，运行 `dotnet publish -c Release`。输出位于 `bin/Release/net8.0-windows/publish/`。请保留整个目录，目标电脑需要 .NET 8 桌面运行时。

## 使用

- 点击「新增密钥」，从下拉菜单选择供应商，或点击底部「自定义」。
- 填入用途和密钥。账号、备注和 Base URL 可选。
- 点击星标置顶。点击铅笔编辑或删除。
- 默认使用内置深色背景。把有使用权的图片命名为 `wallpaper.png` 放在项目根目录，重新编译即可替换。图片会嵌入应用，请勿分发带私人壁纸的构建。

## 数据和安全边界

- 密钥库位于 `%LOCALAPPDATA%\KeyShelf\vault.bin`，使用 Windows DPAPI 当前用户范围加密。没有独立主密码，同一用户权限下运行的其他程序仍可能解密数据。请勿把这个文件当作跨设备备份。
- 复制后约 30 秒尝试清空未被替换的剪贴板内容。Windows 剪贴板历史、云同步和第三方工具仍可能保留副本。
- 保存和浏览不需要联网。点击「刷新」直接向 DeepSeek 查询余额。自动查询默认关闭，在左下角「设置」开启后，程序启动或开启时立即查询，运行中每 60 秒刷新一次，最小化时继续，退出后停止。OpenAI 模型列表检测仍需手动确认。自定义域名不参与检测。查询成功不保证具体模型可调用。
- 未经独立安全审计。报告问题时请勿附上真实密钥、密钥库或未经脱敏的截图。

## 测试

`dotnet run -c Release -- --test` 使用临时密钥库和虚构数据测试读写、编辑、供应商选择、界面切换，以及模拟的剪贴板重试和余额刷新。需要交互式 Windows 桌面。退出码 0 表示通过。

## 许可

项目代码采用 [MIT](LICENSE)。供应商图标来自 [Lobe Icons](https://github.com/lobehub/lobe-icons)，保留[原许可](LICENSE-icons.txt)。品牌商标归各自权利人所有。
