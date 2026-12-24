# Windows 64 位独立构建与启动验证

构建日期：2026-12-24  
Unity：2022.3.62f3c1  
目标：StandaloneWindows64

## 构建结果

- 结果：`Succeeded`
- 错误：0
- 警告：0
- 构建耗时：11.60 秒
- 构建目录大小：87,722,276 bytes（约 83.66 MiB）
- 可执行文件：`D:\unity project\TengwangVR\Builds\Windows\TengwangNightCorner.exe`
- 压缩包：`求职材料\04_作品集\可运行Demo\TengwangNightCorner_Windows64.zip`
- 压缩包大小：38,425,455 bytes（约 36.64 MiB）

## 实际启动验证

- 使用 `1280 × 720` 窗口模式启动独立程序。
- 进程在 5 秒后仍保持运行，窗口标题为 `TengwangVR`。
- 运行环境检测：NVIDIA GeForce RTX 4060 Laptop GPU，显存约 7.8GB，Direct3D 11。
- 输入系统正常初始化，未出现启动崩溃。

## 操作

- `Space`：切换楼阁模型的菲涅尔选中高亮；画面左下会显示当前状态。
- `Esc`：退出独立程序。

## 边界

- 这是桌面窗口演示版，不是 VR 头显真机版本。
- 未在 Pico、Quest 或其他一体机/PC VR 头显中测试，不宣称真机帧率或 XR 交互兼容。
