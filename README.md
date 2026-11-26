# 奶龙桌宠

奶龙桌宠是一个 160 × 120 的透明桌面浮窗。待机时托腮，打字时播放 61 帧大笑动画，1 秒内按键达到 11 次就切到贴脸大笑。按住奶龙可以拖动浮窗。

![奶龙桌宠的待机、打字和快速打字状态](docs/preview.png)

## 下载和运行

1. 打开仓库的 [最新发布页](https://github.com/dashuaige-cn/typing-dragon/releases/latest)。
2. 展开页面下方的 **Assets**，按电脑系统选择对应的 ZIP。
3. 解压后，按下面的步骤打开应用。压缩包内已包含运行所需的素材。

| 系统 | 下载包 | 解压后打开 |
| --- | --- | --- |
| Windows | [NaiLong-Windows.zip](https://github.com/dashuaige-cn/typing-dragon/releases/latest/download/NaiLong-Windows.zip) | `奶龙桌宠/奶龙桌宠.exe` |
| macOS 11 及以上 | [NaiLong-macOS.zip](https://github.com/dashuaige-cn/typing-dragon/releases/latest/download/NaiLong-macOS.zip) | `奶龙桌宠-Mac/奶龙桌宠.app`，Apple 芯片和 Intel 使用同一个包 |

### Windows

双击 `奶龙桌宠.exe`。奶龙会出现在屏幕右下角，打开任意应用打字即可看到动画。右键奶龙或任务栏通知区域的程序图标，可以让浮窗回到右下角或退出。

### macOS

1. 解压后，将 `奶龙桌宠.app` 拖到「应用程序」，然后双击打开。
2. 要在其他应用打字时触发动画，点菜单栏的「奶龙 → 启用跨应用按键」。在「系统设置 → 隐私与安全性 → 输入监控」里允许「奶龙桌宠」。macOS 11 和 12 从「系统偏好设置 → 安全性与隐私 → 隐私」进入。若系统提示重启应用，从菜单栏退出奶龙后重新打开。[Apple 输入监控说明](https://support.apple.com/en-asia/guide/mac-help/mchl4cedafb6/27/mac/27)
3. 菜单栏的「奶龙」里也可以让浮窗回到右下角或退出。

Mac 版未经过 Apple 公证。如果首次打开被拦截，先确认文件来自本仓库的发布页，再到「隐私与安全性」选择「仍要打开」。[Apple 打开应用说明](https://support.apple.com/zh-cn/102445)

## 源码与验证

- [Windows 源码](windows/) 使用 C# 和 WinForms。在 Windows 上运行 `windows\build.cmd`，输出文件为 `windows\TypingDragon.exe`。
- [macOS 源码](macos/) 使用 Objective-C 和 AppKit。`macos/build.ps1` 可在 Windows 上交叉构建。脚本需要 Zig 0.15.2、macOS 14.5 SDK 和 Python 3，可选用 `rcodesign` 对应用进行临时签名。

Windows 版已在 Windows 11 验证解压后独立运行。Mac 版已验证两种架构、资源完整性和 ZIP 中的可执行权限，Mac 真机启动与输入监控授权尚未实测。
