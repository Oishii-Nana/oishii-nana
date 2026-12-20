# 共鸣 Resonance · 0.1.46.0

Dalamud API 15 插件。使用 `/resonance` 或 `/reson` 打开面板，查看本机动作替换、管理动作库，或与配对好友分享动作。发言控制可独立在本机运行。

这是 0.1.46.0 的公开源码快照。与线上安装包的区别是：自编译客户端默认连接本机，不包含生产服务地址。使用已发布版本请返回[插件目录](../../README.md)。

## 构建客户端

在 Windows x64 上安装 .NET 10、PowerShell 7.6 或更新版本，并准备国服 Dalamud API 15 开发依赖。脚本从 `%APPDATA%\XIVLauncherCN\addon\Hooks\dev` 读取程序集，其他安装位置请调整 [build.ps1](build.ps1) 中的 `$d`。仓库不分发游戏或框架 DLL。

从本目录执行：

```powershell
pwsh -NoProfile -File ./build.ps1
Get-ChildItem ./test-*.ps1 | ForEach-Object {
    pwsh -NoProfile -File $_.FullName
    if ($LASTEXITCODE) { throw $_.Name }
}
```

构建产物为同级 `../Preview/Resonance.dll` 和 `Resonance.json`。使用单独的开发配置测试，避免与已安装版本同时加载。

## 本机配对服务

使用 Node.js 24（内置 SQLite），无需 npm 安装。先跑测试，再启动服务：

```powershell
cd Resonance.Server
node --test test.mjs *.test.mjs
node server.mjs
```

默认监听 `127.0.0.1:17891`。另开终端运行 `Invoke-RestMethod http://127.0.0.1:17891/healthz` 检查服务，按 Ctrl+C 停止。默认数据库为服务目录下的 `Resonance.db`，可通过 `RESONANCE_DB` 指定文件，端口由 `RESONANCE_PORT` 指定。

客户端加载时使用 [ServiceAddress.cs](Resonance.Shared/ServiceAddress.cs) 的 `Family` 常量。自建远程服务时将其设为自己的 HTTPS 源地址并重新编译。不要把管理界面、数据库或本机监听端口直接暴露到公网。

## 代码入口

- [Plugin.cs](Resonance.Client/Plugin.cs)：插件生命周期、配置和命令。
- [Pair.cs](Resonance.Client/Pair.cs)：好友配对和同步；[共享库](Resonance.Shared/)：权限、档案与动作扫描。
- [server.mjs](Resonance.Server/server.mjs)：配对服务和存储。测试使用临时数据，不代表游戏内双端验收。

## 许可证

[MIT](LICENSE) 仅适用于本目录中的 Resonance 项目，不包含外部依赖及仓库内其他插件。
