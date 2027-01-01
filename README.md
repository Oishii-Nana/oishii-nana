# Oishii Nana · Dalamud 插件

[插件主页](https://oishii-nana.github.io/oishii-nana/) · [安装清单](https://oishii-nana.github.io/oishii-nana/repo.json) · [反馈问题](https://github.com/Oishii-Nana/oishii-nana/issues)

在 Dalamud 的自定义插件仓库设置中添加以下地址，保存后在插件安装器中搜索项目名：

```text
https://oishii-nana.github.io/oishii-nana/repo.json
```

## 角色外观

**Customize+++** · 输入 `/c+++`，在经典和增强界面间切换。共用 Customize+ 的模板与角色配置，支持全身骨骼图、镜像编辑和中英文搜索。请保留 Customize+，先停用旧版 Customize++。 [1.0.0.8 源码与许可](docs/OishiiNanaCustomizeTriple-1.0.0.8-source.zip) · [上游](https://github.com/link-0402/CustomizePlusPlus)

**Neuro Bone Editor** · 在三维视图中调整骨骼、体型和角色外观。 输入 /nbe 打开。请先停用对应原版，配置独立。 [1.0.1.8 源码与许可](docs/OishiiNanaNeuroBoneEditor-1.0.1.8-source.zip) · [上游](https://github.com/neuroneko-404/NeuroBoneEditor)

**Neuro Stitch** · 在三维预览中修改服装、缝合部件和合并模组。 输入 /nst 打开。请先停用对应原版，配置独立。 [1.0.1.4 源码与许可](docs/OishiiNanaNeuroStitch-1.0.1.4-source.zip) · [上游](https://github.com/neuroneko-404/NeuroStitch)

## 动作与舞蹈

| 项目 | 用途 | 开发资料 |
| --- | --- | --- |
| [共鸣 Resonance](projects/Resonance/) | 查看动作替换，按好友控制分享范围 | [客户端](projects/Resonance/Resonance.Client/) · [共享库](projects/Resonance/Resonance.Shared/) · [配对服务](projects/Resonance/Resonance.Server/) |
| SoloDance 单人群舞 | 单人编排多人舞蹈，实验版 | [发布清单](docs/repo.json) |

## 简中本地化 · 成人向

| 项目 | 用途 | 对应版本源码 |
| --- | --- | --- |
| [Entwine](https://github.com/Kyuwu/Entwine) | 角色接触与互动反馈 | [1.11.0.0](docs/OishiiNanaEntwine-1.11.0.0-zh5-source.zip) · [维护工具](tools/entwine/) |
| Plappy | 多人动画库，输入 /plappy 打开。按 Penumbra 文件夹自动分组，支持整包排除、还原及 GPose 搭档外观合集；多人同步要求双方的 Slappy & Grabby ≥ 0.1.1874 | [1.0.1.3 简中修改版源码](docs/Plappy-1.0.1.3-source.zip) · [汉化仓库](https://github.com/wozaiha/Plappy) |
| Slappy & Grabby | 抓握、牵手与好友同步；支持 Plappy 多人动画和独立邀请权限 | [0.2.56.0](docs/OishiiNanaSlappy-0.2.56.0-zh4-source.zip) |
| [Stripher](https://github.com/goosemasseuse/stripher) | 按伤害、动作、交易或骰局分阶段更换穿搭 | [0.6.0.0](docs/OishiiNanaStripher-0.6.0.0-zh1-source.zip) |
| [Cummy](https://github.com/RaylaPetal/cummy) | 18+ · 身体与面部叠层，已内置 [Mod 资源](docs/OishiiNanaCummy-2.7.3.1-mod-assets.zip)，无需另装 | [2.7.3.1](docs/OishiiNanaCummy-2.7.3.1-zh1-source.zip) |
| [Oathbound](https://github.com/RaylaPetal/Oathbound) | 双方自愿的角色互动与装扮 | [0.3.9.1](docs/OishiiNanaOathbound-0.3.9.1-zh4-source.zip) |
| Corruption | 附近玩家动作互动与进度（需 Glamourer） | [0.4.5.1](docs/OishiiNanaCorruption-0.4.5.1-zh3-source.zip) |

安装版本以 [repo.json](docs/repo.json) 为准。上表的源码包对应指定版本，不是插件安装包。各项目分别遵循自己的授权条款。

[历史版本源码归档](archives/sources/README.md) · 历史源码压缩包保留原始内容，已移至 GitHub 仓库归档目录，不再随 Pages 分发。

## 维护约定

- 新增源码放在 `projects/<项目名>/`，维护脚本放在 `tools/<项目名>/`。
- `docs/` 用于 GitHub Pages 分发。保留已发布的插件安装包路径和订阅地址，避免旧客户端更新失败；最新版对应源码保留在 `docs/`，历史源码移至 `archives/sources/` 并更新归档索引。
- 反馈时请附项目名、版本、复现步骤和预期结果。请勿上传完整配置、配对凭据或玩家隐私数据。
