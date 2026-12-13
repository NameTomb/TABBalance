# TABBalanceUI —— 数值管理器（配套工具）

给 [TABBalance](README.md) 做的图形化配置程序：**双击 exe 就能用**，拖滑块改数值、换预设、导入导出配置。

![主界面](docs/screens/01-all.png)

## 下载

- **程序**：Releases 里的 `TabBalanceUI_v1.0.zip`（含 exe + 使用说明）
- **源码**：仓库根目录的 `TABBalanceUI_v1.0_src.zip`，或本目录 `ui/` 下的文件

## 它做什么

| 功能 | 说明 |
|---|---|
| 改数值 | 左侧分类，右侧滑块；按档位吸附（生命 10、造价 5），金色 = 与��版不同 |
| 预设 | 内置 4 套官方预设；自建预设放 `游戏目录\预设文件夹` |
| 导入/导出 | 支持 .cfg 导入导出，导入前比对规则数，告诉你缺哪几条 |
| 写回 | 改完点【写入游戏】，直接写入游戏目录的 `TABBalance.cfg` |
| 安装模组 | 【设置】→【安装 / 更新模组】写 dll 并注入启动项 |

## 和模组的关系

UI 是**独立程序**，不放进游戏目录。模组（TABBalanceMod.dll + TABBalance.cfg）才在游戏根目录，
UI 只负责去改那份 cfg。

- 模组：https://github.com/NameTomb/TABBalance
- 本工具：同一个仓库，`ui/` 目录

## 构建

需要 .NET Framework 4.x 的 csc.exe（Windows 自带）：

```powershell
powershell -ExecutionPolicy Bypass -File tools\build.ps1
python tools\package.py
```

`build.ps1` 会从 `F:\dpsk\projects\tab-balance-mod` 读模组的 dll / cfg / 四套预设嵌进 exe，
所以模组更新后重跑一次构建就能同步。

## 界面截图

`docs/screens/` 下有 17 张：主界面、分类、预设、导入、设置、窄屏/宽屏适配等。
