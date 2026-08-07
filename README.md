# OpenCode 中文乱码修复（Windows PowerShell）

适用于：Windows 10 / Windows 11，opencode 调用 PowerShell 时中文显示为乱码。

## 一、问题背景

- Windows PowerShell 5.1 默认按系统 ANSI 代码页输出（简体系统 GBK/936，繁体/BIG5 系统 950），而 opencode 按 **UTF-8** 解析子进程输出，两边编码不一致导致中文乱码。
- opencode 调用 shell 时固定带 `-NoProfile` 参数，因此**修改 PowerShell profile 对 opencode 无效**。
- 本方案通过替换 opencode 使用的 shell 为一个「编码代理」解决，**不影响你直接打开 PowerShell 的正常使用**。

## 二、方案原理

本目录的 `pwsh.exe` 是一个约 5KB 的自编译代理程序，它做的事情：

1. 文件名 `pwsh` 让 opencode 识别为 PowerShell，按 `-Command` 参数调用它；
2. 把命令用 `-EncodedCommand`（UTF-16LE + base64）交给系统 PowerShell 执行，彻底绕开命令行引号与编码问题；
3. 启动时先把控制台切到 UTF-8（`Console.OutputEncoding = Encoding.UTF8`），子进程输出即为 UTF-8，opencode 正常解析；
4. 命令前注入初始化代码，一次性修复 PS 5.1 的三个中文编码缺陷：
   - `$ProgressPreference='SilentlyContinue'`：抑制 PS 5.1 的 CLIXML 进度噪音；
   - `$OutputEncoding=[System.Text.UTF8Encoding]::new()`：管道传给原生程序（python/git 等）的中文改用 UTF-8 编码，避免默认 US-ASCII 把中文变成 `?`；
   - `$PSDefaultParameterValues`（Get-Content / Set-Content / Add-Content / Out-File / Import-Csv / Export-Csv 默认 `-Encoding UTF8`）：PS 5.1 的文件读写默认 ANSI（GBK/936），读 UTF-8 文件或写含中文内容会乱码，统一强制 UTF-8；
5. 无参数启动时（opencode 交互式终端）自动进入交互模式，转发给系统 PowerShell（交互模式不注入初始化代码，需手动执行 `Get-Content -Encoding UTF8`）。

## 三、所需材料

| 文件 | 说明 |
| --- | --- |
| `pwsh.exe` | 代理程序，已编译好，直接使用 |
| `PSWrap.cs` | 代理源码，供查看或按需重新编译 |
| `README.md` | 本教程 |

材料已按 `.config/opencode/bin` 的部署形态整理好。

## 四、部署步骤

> **关键约束**：代理文件名必须是 `pwsh.exe` 或 `powershell.exe`。
> opencode 依据**可执行文件的名字**判断它是否为 PowerShell：只有 basename 是 `pwsh` 或 `powershell`（不带扩展名）时，opencode 才会用 `-NoLogo -NoProfile -NonInteractive -Command <命令>` 的方式调用；换成其它名字（如 `pwsh2.exe`）会被当成通用 shell，改用 stdin 交互调用，代理收不到 `-Command`，会退回交互模式、命令无法执行。

### 1. 复制文件

把 `pwsh.exe` 和 `PSWrap.cs` 复制到：

```
C:\Users\<你的用户名>\.config\opencode\bin\
```

> 若目录不存在，先创建。建议保持此目录结构，便于日后维护。

### 2. 修改 opencode 配置

编辑（不存在则新建）：

```
C:\Users\<你的用户名>\.config\opencode\opencode.json
```

加入 `shell` 项（放在最外层，与 `$schema` 同级）：

```json
{
  "$schema": "https://opencode.ai/config.json",
  "shell": "C:\\Users\\<你的用户名>\\.config\\opencode\\bin\\pwsh.exe"
}
```

**关键注意**：
- 文件必须用 **UTF-8 编码**保存（opencode 按 UTF-8 读取）。不要用记事本默认的 ANSI/BIG5 保存。
- 若你的 Windows 用户名是中文，路径照常写入即可，`\\` 双反斜杠不能省略。

### 3. 重启 opencode

完全退出后重新启动。

### 4. 验证

在 opencode 中执行：

```
Write-Output "中文测试：你好，世界"
```

正常应输出 `中文测试：你好，世界`（无乱码、无 CLIXML 噪音）。

## 五、繁体/BIG5 系统是否通用

**通用，无需修改或重新编译。** 原因：

- 命令传递使用 `-EncodedCommand`（UTF-16LE 固定编码），**不依赖系统 ANSI 代码页**（BIG5 950 / GBK 936 / 简体 UTF-8 均可）；
- 输出被代理主动切为 UTF-8，与系统默认内码无关；
- 简体或繁体中文内容都能正确传递与显示。

唯一注意点仍是：`opencode.json` 必须用 UTF-8 保存，且 JSON 中用户目录的路径（即使含繁体中文）照常写入。

## 六、回滚

如要恢复默认：

1. 删除 `opencode.json` 中的 `shell` 项；
2. 删除 `bin` 目录下的 `pwsh.exe`（可保留 `PSWrap.cs` 备用）。

## 七、维护 / 重新编译

代理面向 .NET Framework 4.x，Windows 自带编译器和运行时，无需额外安装。

修改 `PSWrap.cs` 后重新编译（在 `power_fix` 目录执行）：

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize /out:pwsh.exe PSWrap.cs
```

> 更新已部署的 exe 时，先**退出 opencode** 再覆盖 `pwsh.exe` 即可（文件名不能改，见上文「关键约束」；如需先验证新版本，可先编译成临时名测试，通过后再改回 `pwsh.exe`）。

## 八、常见问题

| 现象 | 处理 |
| --- | --- |
| `Get-Content` 读 UTF-8 文件乱码 | 代理已注入 `$PSDefaultParameterValues` 默认 `-Encoding UTF8`；若文件是 GBK 编码，手动加 `-Encoding Default` |
| 管道传给原生程序的中文变 `?` | 代理已注入 `$OutputEncoding` 为 UTF-8；PS 5.1 会带 BOM，个别对 BOM 敏感的工具可去掉前缀 |
| 首次运行报 `EPERM` | Windows Defender 对新 exe 的实时扫描，稍候重试或复制一份再运行 |
| 覆盖 `pwsh.exe` 报文件被占用 | 该文件正被 opencode 使用，先退出 opencode 再覆盖；文件名不可改 |
| opencode 交互式终端 | 代理无参数时自动进入交互模式，可正常使用 |
| 其它程序/直接 PowerShell 受影响？ | 不会。`shell` 只在 opencode 配置中生效 |
