# TABBalance UI —— 数值管理器（配套工具）

**独立仓库**：https://github.com/NameTomb/TABBalanceUI

给 [TABBalance](README.md)（数值修改器）做的图形化配置程序：双击 exe 就能用，
拖滑块改数值、换预设、导入导出配置、一键写入游戏。

## 下载

- **程序**：到 [TABBalanceUI Releases](https://github.com/NameTomb/TABBalanceUI/releases) 下载
  `TabBalanceUI_v1.3.5.zip`
- **源码**：本仓库不再包含 UI 源码，见 [NameTomb/TABBalanceUI](https://github.com/NameTomb/TABBalanceUI)

## 和本仓库（模组）的关系

UI 是**独立程序**，不放进游戏目录。模组（TABBalanceMod.dll + TABBalance.cfg）才在游戏根目录，
UI 只负责去改那份 cfg。

两个项目分开维护：

| 项目 | 仓库 | 说明 |
|---|---|---|
| 数值修改器 | [TABBalance](https://github.com/NameTomb/TABBalance) | dll + cfg + 预设 |
| 数值管理器 | [TABBalanceUI](https://github.com/NameTomb/TABBalanceUI) | 图形化配置工具 |
