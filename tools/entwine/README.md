# Entwine 简中版维护

从 1.5.0.3 开始，**Heel 2、单词搭档名、共享预设**是同一构建的必选项。不要用旧版 DLL 或独立安装器替代。Simple Heels 为玩家自选插件，不随简中版分发。

- 仓库根目录执行 `pwsh -File tools/entwine/Prepare-Next.ps1 -Destination ../entwine-next`。脚本从当前公开清单锁定源码包，检查 Heel、短名、预设相关文件与构建入口，解到新目录，不修改游戏。
- 更新汉化词条或上游源码时，沿用该目录的 Build.ps1、HeelLink.cs、HeelPanel.txt、SharedPresets.cs、Test-Heel.ps1 和 HeelTests.cs。上游变更时更新校验值、上游版本和必要的适配点；发生冲突先修复，不跳过检查。
- 设置 build.json 的四段递增版本及源码地址，更新 NOTICE.txt。见 BUILD.txt 运行 Build.ps1；测试通过才生成安装包。新源码包沿用 OishiiNanaEntwine-版本-zh5-source.zip，根目录直接放完整构建文件。
- 上传版本化安装包及源码包，确认公开下载哈希后再更新 docs/repo.json。插件简介只含原文翻译。不能上传个人配置、备份、临时安装器或构建目录。
- 离线验证不代表游戏内验证。切换搭档、换鞋、坐姿和睡姿时核对面板；关闭开关、遣返搭档、停用 Simple Heels 后检查恢复情况。Simple Heels 接口变化时需重新适配。

四个开关按本地搭档名保存，跟随本体临时调整默认关闭。原版只同步其支持的普通预设。