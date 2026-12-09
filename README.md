# GPU Stress & Diagnostics

两个 Windows 下的小工具，用来判断「游戏崩溃 / 花屏 / 掉驱动」到底是**驱动或游戏 bug**，还是**显卡硬件不稳定**。

| 工具 | 作用 |
|---|---|
| `GpuStress.exe` | D3D11 compute shader 压力测试 + 结果回读校验，检测计算错误、设备移除（TDR）、驱动重置 |
| `VulkanStress.exe` | Vulkan compute 压力测试，检测提交超时（GPU hang）和结果异常 |
| `gpu-stress.html` | 浏览器 WebGL 压力测试，适合快速看整机/驱动是否稳 |

![stress test](edge-stress-shot.png)

## 基于什么 / 实现了什么

**基于**：Windows 原生 D3D11 / DXGI / Vulkan API，通过 C# P/Invoke 直接调用；不依赖第三方图形库、SDK 工程或 NuGet 包。

**实现**：

- `GpuStress`：D3D11 compute shader 持续负载 + 可选结果回读校验，检测计算错误、设备移除（TDR）、驱动重置；
- `VulkanStress`：Vulkan compute 队列提交、fence 超时检测、结果校验；
- `gpu-stress.html`：WebGL 压力页，快速判断整机 / 驱动稳定性；
- 统一输出 `RESULT OK / FAILED / UNSTABLE` 和退出码，方便脚本化。

## 编译

只需要 Windows 自带的 .NET Framework 4.x，不需要 Visual Studio 或 Windows SDK：

```powershell
.\build.ps1
```

输出在 `dist\GpuStress.exe` 和 `dist\VulkanStress.exe`。

## 用法

### GpuStress

```powershell
.\dist\GpuStress.exe [adapterIndex] [threads] [iters] [inner] [seconds] [seed] [verify]
```

| 参数 | 默认 | 说明 |
|---|---|---|
| `adapterIndex` | 0 | DXGI 适配器序号（0 通常是独显或第一块显卡） |
| `threads` | 262144 | 并行线程数 |
| `iters` | 200 | 每个线程的循环次数 |
| `inner` | 4 | 每轮内层运算次数 |
| `seconds` | 60 | 持续时间 |
| `seed` | 1 | 随机种子（用于复现） |
| `verify` | 关 | 加上后把结果回读，检查是否出现 0 值/校验和异常 |

示例（跑 30 秒并校验）：

```powershell
.\dist\GpuStress.exe 0 262144 200 4 30 1 verify
```

输出以 `RESULT OK` 或 `RESULT FAILED: ...` 结尾，退出码 0 成功、2 失败。

### VulkanStress

```powershell
.\dist\VulkanStress.exe [seconds] [cmdBufCount] [dispatchesPerCmd] [bufferBytes]
```

| 参数 | 默认 | 说明 |
|---|---|---|
| `seconds` | 60 | 持续时间 |
| `cmdBufCount` | 4 | 命令缓冲数量 |
| `dispatchesPerCmd` | 128 | 每个命令缓冲里的 dispatch 次数 |
| `bufferBytes` | 67108864 | 压力缓冲大小（64 MiB） |

```powershell
.\dist\VulkanStress.exe 30 4 128 67108864
```

输出 `RESULT OK` / `RESULT UNSTABLE` / `RESULT FAILED`。出现 `vkWaitForFences TIMEOUT` 通常意味着 GPU hang 或驱动失去响应。

### WebGL

直接用浏览器打开 `gpu-stress.html`，页面会持续跑 WebGL 渲染并显示帧率。适合快速判断「浏览器/整机是否稳定」，但不能替代 D3D11/Vulkan 的硬件级校验。

## 判读建议

- **两个工具都稳定，只有某个游戏崩**：更像游戏 bug、驱动兼容性或反作弊冲突。
- **D3D11 报 `DEVICE_REMOVED` / `RESULT FAILED`，Vulkan 超时**：优先怀疑驱动、超频/降压、供电或显存稳定性。
- **`verify` 回读出现大量 0 或校验和不一致**：计算单元/显存可能不稳定，建议恢复默认频率、更新或回滚驱动后复测。
- **只有高负载才复现**：检查温度、功耗墙和电源；笔记本尤其容易撞功耗墙。

## 注意

- 压力测试会让 GPU 满载，可能触发驱动重置甚至蓝屏；先保存工作，别在远程会议/渲染任务中跑。
- 两个 exe 都是 32/64 位通用的 .NET Framework 程序，需要系统里有 `d3d11.dll` / `vulkan-1.dll`；Vulkan 工具要求已安装显卡驱动自带的 Vulkan runtime。
- 代码通过 P/Invoke 直接调用 COM / Vulkan 函数，没有使用任何第三方库。

## 目录

```
GpuStress.cs          D3D11 compute 压力 + 回读校验
VulkanStress.cs       Vulkan compute 压力 + 超时检测
gpu-stress.html       WebGL 浏览器压力测试
build.ps1             用系统 csc.exe 编译
edge-stress-shot.png  运行截图
```

## 引用与第三方

- D3D11 / DXGI / COM 接口定义参考 Microsoft DirectX 文档与 Windows SDK 头文件；代码中的 P/Invoke 声明为接口定义，未复制 SDK 源码。参考：
  <https://learn.microsoft.com/windows/win32/direct3d11/direct3d-11-advanced-stages-compute-shader>。
- Vulkan 结构体 / 常量参考 Khronos Vulkan Specification：
  <https://registry.khronos.org/vulkan/specs/latest/html/vkspec.html>；`vulkan-1.dll` 由显卡驱动提供，仓库不打包。
- 没有引入第三方库。

## License

MIT
