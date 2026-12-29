# ImageMinify 3.1 性能实测 / Benchmarks

在同一台 Windows 电脑上对比 `b34231d` 和 3.1.0。使用 Release 构建、本地磁盘和 .NET SDK 10.0.102，表中时间均取中位数。

| 场景 / Workload | b34231d | 3.1.0 | 吞吐量 / Throughput |
| --- | ---: | ---: | ---: |
| 导入 10,000 个路径 / AddPaths | 552.691 ms | 115.397 ms | 4.79× |
| 原图与输出均未改变，再次执行 PNG → WebP / Verified repeat run | 631.746 ms | 0.189 ms | ≈ 3,342× |

路径测试预先创建 10,000 个空的 PNG 占位文件。用 200 条路径预热后，以新视图模型重复 5 次，计时范围仅为 `AddPaths`。文件创建、后台扫描、界面绘制和图片解码均不计时。

重复处理测试使用仓库内 2048 × 2048 的 `Assets/img.png`，输出到临时目录，WebP 质量设为 82，关闭变大跳过。先实际编码一次，再在同一个服务实例内连续执行 7 次。计时包括服务内部的两次内容校验。计时结束后另行读取输出，逐次确认哈希相同。两版输出的 SHA-256 一致。

```text
65C5E443C333246F2CA1946EB496B29D86C506C7339B47631BDF7CE7D778B413
```

**适用范围**　复用依赖同一会话、相同路径和设置，以及内容完全一致的源文件和输出。首次处理仍需编码并计算摘要。修改文件、切换参数、覆盖原图、关闭复用或重启程序都会影响结果。硬件、磁盘缓存和图片大小也会影响时间。这组数据不能推算首次编码或任意批次的加速比。

## 复现 / Reproduce

在 Windows 仓库根目录运行以下命令。对比时将相同的 `tests/Benchmarks` 源文件复制到基准版本的对应路径，两次使用相同的 SDK 和输入。

```powershell
dotnet run --project tests/Benchmarks/Benchmarks.csproj -c Release -- Assets/img.png
```

Run the command from the repository root on Windows. Copy the benchmark project into a checkout of `b34231d` for the baseline. Use the same SDK, machine and input. The path test takes the median of five calls with 10,000 existing empty files after a 200-path warm-up. It excludes background scanning and rendering. The second test takes the median of seven repeated calls on a warm disk cache after one full WebP encode at quality 82. The timer includes source and output verification, with a separate consistency check after each run. Only matching files and settings in the same session qualify. First-time encoding still incurs encoding and hashing costs.
