<div align="center">

# CloseGuard

**点 X 就真退出——盯住那些"关不掉"的 Windows 程序**

单文件 · 免安装 · C# WinForms 全自绘 · .NET Framework 4

</div>

---

很多 Windows 程序点右上角的 X 并不会退出：它只是把窗口藏起来，缩到托盘继续占内存、联网、推广告。
任务管理器里它还活着，你得手动去结束进程。

CloseGuard 就是干这件事的：常驻托盘，盯着你指定的程序，一旦发现"点了 X、窗口不见了、进程却还在"，就按你设的规则把它彻底结束；
如果是加速器 / 代理类程序，还会先把系统代理断开、把子进程和附加进程一起收掉，避免断网和后台残留。

---

## 它有什么

| | |
| --- | --- |
| **规则化守护** | 每个程序一套规则：按进程名命中，可勾选"缩到任务栏也算关闭（Electron 类）"、"先断开系统代理（加速器 / 代理类）"、"先结束子进程"、额外要结束的进程 |
| **一键扫描** | 扫描当前正在运行的程序，列表里勾选即加入，支持全选 / 取消全选 |
| **三套主题** | 雾玻璃（液态玻璃 + 动效）、平面、像素风（点阵字体 + 像素草地湖泊场景）；主题色可换，界面不透明度 / 背景模糊 / 纱浓度三个滑块实时生效 |
| **背景随你** | 图片或视频背景，选视频会直接落到 Wallpaper Engine 的动态壁纸库 |
| **真·点 X 退出** | 主窗口点 X 直接退出进程（不偷偷缩托盘）；托盘常驻，开机自启可选 |
| **配置可搬** | 规则与外观导出成一份纯文本，换电脑导回来即可 |
| **自带安装程序** | `CloseGuard-Setup.exe`：可选安装位置、开机自启、桌面快捷方式，控制面板可直接卸载 |
| **开机自启是真的** | 开关即时写 HKCU\Run（"exe" --tray），写不进自动弹回并提示；启动时把旧路径改成当前 exe，程序挪目录也不失效 |
| **关于页接上 GitHub** | 作者 `-anion-` 和「更新状态」后的仓库地址都是可点文字链接（悬停出下划线）；检查更新直接读 GitHub Releases 比对版本，有新版本弹「去下载」 |

## 截图

**主界面 · 雾玻璃**

![主界面 雾玻璃](screenshots/01-main-glass.png)

**主界面 · 像素风（点阵字体 + 像素地形）**

![主界面 像素风](screenshots/02-main-pixel.png)

**设置 · 启动**

![设置 启动](screenshots/03-settings-startup.png)

**设置 · 主题（三滑块 / 主题色 / 背景）**

![设置 主题](screenshots/04-settings-theme.png)

**扫描程序 · 勾选即添加**

![扫描程序](screenshots/05-scan.png)

**安装程序**

![安装程序](screenshots/06-setup.png)

**设置 · 关于（版本 / 作者 / 检查更新都接上 GitHub）**

![设置 关于](screenshots/07-about-links.png)

**设置 · 启动（登记命令可核对，自启写失败会回弹）**

![设置 启动](screenshots/09-startup-autostart.png)

**切到像素风时的胶囊提示（三套主题各报各的）**

![像素风提示](screenshots/08-pixel-toast.png)

## 下载 & 安装

到 [Releases](../../releases) 下载最新的 `CloseGuard-Setup-x.y.z.exe`，双击安装：

- 安装位置可选（默认 `%LOCALAPPDATA%\Programs\CloseGuard`，不需要管理员权限）
- 可选开机自启动（写 `HKCU\...\Run`，登录后静默进托盘）
- 可选创建桌面快捷方式、装完立即运行
- 卸载：控制面板「应用」里直接卸，或者装目录里的 `Uninstall.exe`

不想装也可以：下载 `CloseGuard.exe` 直接双击运行，绿色单文件。

## 从源码构建

只需要 Windows 自带的 .NET Framework 4 编译器，没有任何 NuGet 依赖：

```bat
build.bat
```

产物：`CloseGuard.exe`（主程序）和 `CloseGuard-Setup-x.y.z.exe`（安装程序，主程序以资源形式打包在里面）。

也可以手动编译：

```bat
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe ^
  /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /r:System.Web.Extensions.dll /r:System.Core.dll /r:System.Management.dll ^
  /win32icon:CloseGuard.ico /resource:CloseGuard.ico,CloseGuard.app.ico ^
  /resource:art\grass128.png,cg_grass128.png /resource:art\flower128.png,cg_flower128.png ^
  /resource:art\water128.png,cg_water128.png /resource:art\tree.png,cg_tree.png ^
  CloseGuard.Core.cs CloseGuard.UI.cs CloseGuard.Settings.cs CloseGuard.Version.cs
```

> 需要 WPF 两个程序集（`PresentationCore.dll` / `WindowsBase.dll`）用作背景模糊，路径见 `build.bat`。

## 怎么用

1. 第一次打开，点 **扫描程序** 或 **手动添加**，把你那些"点 X 不退出"的软件加进来
2. 右侧「规则设置」里把 **启用这条规则** 打开，按需勾上"缩到任务栏也算关闭"（Electron 类常见）、"先断开系统代理"（加速器 / 代理类）
3. 之后正常用那些软件，点 X —— CloseGuard 会替你把它彻底结束
4. 列表里勾选框只表示"启用"：勾上立刻生效，取消勾选只是不再处理

小提示：

- 想调整外观去 **设置 → 主题**，三个滑块拖动是实时预览
- 想让换机时省事，用 **设置 → 配置** 导出一份文本
- 主窗口点 X 会直接退出程序；只想留后台就关掉那个开关（默认就是真退出）

## 项目结构

```
CloseGuard.Core.cs            规则 / 配置 / Win32 封装 / 守护线程 / 进程扫描 / 日志 / 路径
CloseGuard.UI.cs              自绘控件（按钮、开关、输入框、列表、胶囊提示、弹层、托盘菜单）、主窗、扫描窗、像素地形
CloseGuard.Settings.cs        设置窗（主题 / 配置 / 启动 / 维护 / 关于）、滑块、色卡、背景选择
CloseGuard.Version.cs         版本号（编进 exe）
CloseGuard.Setup.cs           安装 / 卸载程序
CloseGuard.Setup.Version.cs   安装程序版本号
CloseGuard.ico                图标（全 PNG 帧，程序里自己解帧，不用 Icon.ToBitmap）
art/                          像素风地形瓦片（草 / 花 / 水 / 树），编进 exe 当资源
docs/使用说明.md              面向使用者的完整说明
docs/功能设计书.md            每个版本的改动与设计取舍
VERSION.txt                   版本更新记录
screenshots/                  README 用截图
```

## 一些实现上的取舍

- **单文件交付**：不用 NuGet、不引第三方 UI 库，`csc` 直编；所有控件自绘，界面完全由主题令牌驱动
- **窗口行为按普通应用做**：不置顶、有任务栏按钮、可最小化 / 最大化 / 拉伸、记住窗口位置
- **全局动画计时器 + 控件自带计时器分离**：主窗最小化或隐藏到托盘时全局动画会暂停，所以胶囊提示这类必须"到点自己消失"的东西，用控件自己的计时器，避免卡在屏幕上
- **老式文件对话框**：`IFileDialog`（`AutoUpgradeEnabled=true`）在本程序里会卡死，一律走老式对话框，路径先 `Path.GetFullPath`
- **像素风**：硬边、无圆角、无渐变、动效走 steps；中文用黑体、英文数字用点阵字体

## 常见问题

**Q：会不会误杀？**
A：只有"窗口已经不可见、进程还在"这个既定条件成立时才动手，且只对你启用规则的程序生效；关掉规则就只是观察。

**Q：需要管理员权限吗？**
A：不需要。安装到当前用户目录，自启写在 `HKCU`。结束别的用户或系统进程时才会受权限限制。

**Q：为什么点 X 真的退出了？**
A：这是刻意设计——常驻托盘由托盘图标负责。想长期后台就关掉主窗右上角那个开关。

## 更新记录

**v1.0.2**（2026-12-24）
- 修：开机自启之前是「假开关」——写失败静默返回、开关照样变绿。现在整条写进 `HKCU\...\Run`（`"exe" --tray`）并回读核对，写不进就弹回并提示看日志
- 启动时比对 Run 里的 exe 路径与当前路径，不一致自动改写：程序挪目录 / 换安装位置后开机照样能拉起来
- 设置 → 启动页新增「登记命令」一行，直接把注册表里那条命令摊出来
- 安装器的自启选项同一套逻辑，装完页按回读结果写「已开启 / 写入失败」

**v1.0.1**（2026-12-23）
- 关于页：作者 `-anion-`、「更新状态」后的仓库地址都变成可点链接，悬停出下划线，点了直接开浏览器
- 检查更新正式接上 GitHub：读 `releases/latest` 的跳转拿最新 tag（绕开匿名 API 60 次/小时的限额），已最新弹胶囊，有新版本弹「去下载」，失败给「打开发布页」
- 修：切到像素风时，底部胶囊错报成「已切到雾玻璃主题」

**v1.0.0**（2026-12-23）· 首个公开版本，版本号重排

更早的改动见 [VERSION.txt](VERSION.txt) 与 [docs/功能设计书.md](docs/功能设计书.md)。

## License

[MIT](LICENSE) © -anion- ([@anion233](https://github.com/anion233))
