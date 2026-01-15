# CameraTray

WPF 托盘应用，将普通摄像头当作扫码枪使用：实时取流、识别条码/二维码，自动复制并提示。

## 功能
- 列出本机摄像头，手动刷新/选择，启动/停止取流。
- ZXing 解码：二维码、Code128/39、EAN/UPC、ITF、DataMatrix、PDF417 等。
- 自动复制到剪贴板，可选提示音，2 秒内忽略重复码。
- 窗口关闭或最小化时隐藏到托盘，托盘菜单支持显示/开始/停止/退出。
- 最近扫码列表（保留 50 条）。

## 运行
1. 需要 Windows + .NET 8 桌面运行时。
2. 在仓库根目录执行：
   - 构建：`dotnet build`
   - 运行：`dotnet run`
3. 首次启动后先点击“刷新”列出摄像头，选中后“开始”。

## 已知提示
- 使用 AForge.Video/DirectShow（.NET Framework 版本）时会出现 NU1701 兼容性警告，当前在 .NET 8 下可正常工作，如需纯 net8 包可后续替换为 MediaPipe/OpenCvSharp/DirectShow 底层实现。
- 关闭按钮默认最小化到托盘，如需完全退出请使用托盘菜单“退出”。

## 目录
- `CameraTray.csproj`：项目配置（WPF + WinForms 托盘、ZXing、AForge）。
- `MainWindow.xaml` / `.cs`：界面与摄像头/扫码逻辑。
- `App.xaml`：应用入口。

## 后续可选增强
- 增加全局快捷键（启动/停止摄像头、复制开关）。
- 增加前/后缀或回车结尾输出。
- 多摄像头偏好保存，开机自启。
- 导出扫码历史为 CSV/文本。
