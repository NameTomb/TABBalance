# -*- coding: utf-8 -*-
import io, os, zipfile, shutil

root = r"F:\dpsk\projects\tab-balance-ui"
dist = os.path.join(root, "dist")
os.makedirs(dist, exist_ok=True)

guide = r"""TABBalance 数值管理器  v1.3.5
=====================================

这是什么
  给《They Are Billions》数值修改器（TABBalance）配套的可视化界面。
  一个 exe，直接扔进游戏根目录双击就能用：调数值、换预设、导入导出配置、
  安装/卸载模组，不必再手改 cfg 或运行 PowerShell。

要求
  Windows 7 及以上，系统自带 .NET Framework 4.x（Win10/11 默认就有）。
  不需要安装，双击即用。

放在哪里
  这是独立工具，不要放进游戏根目录（那里是游戏和模组的地盘，
  只该有 TABBalanceMod.dll 和 TABBalance.cfg）。
  放桌面、D:\Tools\TABBalance 之类的独立文件夹都行，exe 是单个文件，拷过去就能用。
  程序会自己找游戏目录（Steam 注册表 / 库目录 / 运行中的游戏）；
  找不到就在【设置】里点【浏览…】指一次，之后会记住。

第一次使用请以管理员身份运行
  第一次运行时，程序要往游戏目录里写三样东西：
    TABBalanceMod.dll、TABBalance.cfg、TheyAreBillions.exe.config
  如果游戏装在 C:\Program Files 这类受保护的位置，普通权限会被系统拒绝，
  表现就是"写入失败 / 访问被拒绝"。

  做法：右键 TabBalanceUI.exe →【以管理员身份运行】，把模组装好之后就不必
  每次都提权了（之后改数值、写 TABBalance.cfg，一般普通权限就够）。

界面说明
  左侧
    搜索框        输入单位名 / 属性名（如"射程"）即时过滤
    分类          全部 / 单位 / 建筑 / 僵尸 / 其他攻击 / 研究花费（可再展开小类）
                  每行右侧是本类规则数；金色圆点表示这一类里已有改动
  中间
    改数值的四种方式（随便用哪种）：
      · 拖滑块        按档位吸附，一档一档地跳（生命是 10、造价是 5 这种）
      · 滚轮          列表上下滚动；把鼠标压在滑块轨道上（或按住 Ctrl）才是调值，
                      按住 Shift 一次跳 10 档
      · 单击数字      直接把数字改成任意值（想填 777 就填 777）
      · 上下方向键    鼠标悬停那一行时，↑↓ 微调，Shift+↑↓ 一次 10 档
    条目卡片      标题是中文名，后面的浅色英文是游戏内部 ID
                  卡片右上角"已改 N"表示这张卡里有几项与"原版"不同
                  点标题可折叠/展开；按搜索或"只看已改"时会自动展开
    每一行        属性名 | 滑块 | 当前值 | 原版值 | ↺（还原）
                  拖滑块改值；双击数值输入精确值；点 ↺ 恢复原版
                  滑块上那条竖线是"原版值"的位置，方便看出改了多少
                  金色数值 = 与原版不同
  顶部
    导入配置…     读入一个 .cfg，比对后套用到当前配置
    导出配置…     把当前配置存成 .cfg（可直接当 TABBalance.cfg 用）
    还原全部      所有数值恢复原版
    只看已改      只显示有改动的行
  底部
    统计          已修改 N 项 / 共 M 项（后面标"已写入"）
                  ★ 只要还有改动没写进去，这一行会变成金色的
                    "● N 项改动尚未写入 · 点右下【写入游戏】或按 Ctrl+S"，
                    右下角的按钮也会变成金色并多一个 ● —— 那就是"确认更改"的地方
    预设…         官方预设 + 自建预设，选一个整份套用，或把当前存为新预设
    重新载入      放弃未保存改动，重新读磁盘上的配置
    写入游戏      写入游戏目录（会先备份），重启游戏后生效

快捷键
  Ctrl+O 导入配置    Ctrl+E 导出配置    Ctrl+S 写入游戏    Ctrl+P 预设
  也可以直接把 .cfg 文件拖进窗口来导入。

导入 / 导出（版本核对）
  导出…  生成的文件开头会写三行信息：
           导出于：年月日 时分秒
           程序：TABBalance 数值管理器 vX.Y
           规则：N 条
         这三行是注释，游戏会忽略；所以导出的文件可以直接丢进游戏目录用。

  导入…  读文件后会先比对再问你要不要套用，弹窗里会写清楚：
           文件规则：N 条（若与文件头声明不符也会指出来）
           匹配当前配置：X / Y 条
           文件里多出：N 条 —— 当前版本没有的规则，忽略
           当前缺少：N 条 —— 文件里没有的规则，会恢复原版值
         所以"用旧版本导出的配置"导进来时会明确告诉你会丢哪几条，
         不会闷声把数值改坏。

预设
  预设就是 cfg 文件本身，程序不另算数值。
  · 官方预设（4 套）随程序内置，源码更新后重打包即同步。
  · 自建预设放在 游戏目录\\预设文件夹（和官方那几份放一起）；
    游戏目录没有这个文件夹时，退回 exe 同目录的 \\预设文件夹。
    命名沿用 TABBalance.cfg(你的名字)，界面会一起列出并标"自建"。
  · 想改预设：套用 → 调数值 →【预设…】→【存为新预设…】。
  · 自建预设可以【删除】；官方的不动。
  套用会把当前所有改动整份覆盖，弹窗里会有提示。

安装 / 卸载
  【设置】里可以：
    安装 / 更新模组   写入 TABBalanceMod.dll、TABBalance.cfg，并在
                      TheyAreBillions.exe.config 里加入模组启动项
                      （只增改这两项，你原有的 runtime 配置会保留）
    卸载模组         删除 dll 并移除启动项，保留 cfg（下次安装直接沿用）
    恢复原始配置     用第一次安装前备份的 exe.config 覆盖回去
    打开游戏目录 / 打开备份文件夹

  所有被覆盖的文件都会自动备份到：
    %LOCALAPPDATA%\TABBalance\backup

Windows 拦截提示（重要）
  这个 exe 没有买代码签名证书，所以从网上下载后第一次运行，Windows 可能弹
  "Windows 已保护你的电脑 / 无法识别的应用"：

    点【更多信息】→【仍要运行】即可。程序只读写游戏目录和
    %LOCALAPPDATA%\TABBalance\，不联网、不写注册表启动项。

  想自己确认文件没被改过：对比发布页给出的 SHA256 与 SHA256.txt。
  下载常用命令：  certutil -hashfile TabBalanceUI.exe SHA256

  想把提示去掉只有一条路：给 exe 做代码签名（Authenticode 证书，
  有年费，且新证书还要攒够信誉）。只在说明里写作者名字是没用的——
  签名信息在 PE 里，Windows 只认那个，不认文字署名。

注意事项
  - 写入或安装前请完全退出游戏：模组只在游戏启动时读取配置。
  - 联机时双方必须用同一份 cfg（游戏日志里会打印指纹，一致才能联机）。
  - 存档里已经造好的单位/建筑保留存档数值，新建的才用新数值。
  - 出问题先看游戏目录下的 TABBalance.log；想临时关掉模组：
    删除或改名 TABBalanceMod.dll，或用【设置】→【卸载模组】。
  - 只在《They Are Billions》v1.0.14.29（64 位）上验证过。

文件说明
  TabBalanceUI.exe   程序本体（已内含模组 dll、默认 cfg 与四套官方预设，单文件分发）
"""

p = os.path.join(dist, "使用说明.txt")
io.open(p, "w", encoding="utf-8-sig", newline="\r\n").write(guide)

shutil.copyfile(os.path.join(root, "build", "TabBalanceUI.exe"), os.path.join(dist, "TabBalanceUI.exe"))
shutil.copyfile(os.path.join(root, "README.md"), os.path.join(dist, "README.md"))
shutil.copyfile(os.path.join(root, "RELEASE.md"), os.path.join(dist, "RELEASE.md"))
shutil.copyfile(os.path.join(root, "README.zh.md"), os.path.join(dist, "README.zh.md"))
shutil.copyfile(os.path.join(root, "assets", "TABBalance.en.cfg"), os.path.join(dist, "TABBalance.en.cfg"))

import hashlib

def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()

lines = []
for name in ("TabBalanceUI.exe", "使用说明.txt", "README.md", "README.zh.md", "USER_GUIDE.txt", "RELEASE.md", "TABBalance.en.cfg",
             "第一次启用请用管理员身份运行.txt", "first-run-as-administrator.txt"):
    p2 = os.path.join(dist, name)
    if os.path.exists(p2):
        lines.append("%s  %s" % (sha256(p2), name))
io.open(os.path.join(dist, "SHA256.txt"), "w", encoding="utf-8-sig", newline="\r\n").write(
    "TABBalance 数值管理器 v1.3.5  文件校验\n"
    "下载后可用 certutil -hashfile TabBalanceUI.exe SHA256 对比\n\n"
    + "\r\n".join(lines) + "\r\n")

FIRST_RUN = """第一次启用请用管理员身份运行
========================================

为什么
  第一次运行时，程序要往游戏目录里写三样东西：

    TABBalanceMod.dll            模组本体
    TABBalance.cfg               数值配置
    TheyAreBillions.exe.config   启动项（让游戏加载模组）

  如果游戏装在 C:\\Program Files 这类受保护目录，或者 Windows 的 UAC /
  杀毒软件拦着，普通权限会被系统拒绝。表现就是弹出
  "写入失败 / 访问被拒绝 / 拒绝访问"。

怎么做
  1. 找到 TabBalanceUI.exe
  2. 右键 → 【以管理员身份运行】
  3. 点【设置】→【安装 / 更新模组】

  装好之后就不必每次都提权了：
  之后只是改数值、写 TABBalance.cfg，一般普通权限就够，
  双击打开即可。

如果已经提权还是失败
  · 先完全退出游戏（模组只在游戏启动时读配置）
  · 检查游戏目录是不是只读：右键游戏目录 → 属性 → 取消"只读"
  · 杀毒软件/安全软件把这一个 exe 加入白名单
  · 用【导出配置…】先备份，再试【写入游戏】

其他
  这个程序不联网、不写注册表启动项、不安装服务。
  它只读写两处：游戏目录、%LOCALAPPDATA%\\TABBalance\\（备份与设置）。
"""

p = os.path.join(dist, "第一次启用请用管理员身份运行.txt")
io.open(p, "w", encoding="utf-8-sig", newline="\r\n").write(FIRST_RUN)

GUIDE_EN = """TABBalance Editor  v1.3.5
========================================

What it is
  A visual editor for TABBalance, the in-memory stat mod for They Are Billions.
  One exe: edit values, swap presets, import/export configs, install or uninstall the mod.

Where to put it
  Anywhere EXCEPT the game folder. A folder next to the desktop, or
  D:/Tools/TABBalance, is fine. The game folder should only contain
  TABBalanceMod.dll and TABBalance.cfg.
  The editor finds the game itself (Steam registry, library folders, running game);
  if it cannot, open Settings and browse to the game folder once.

First run
  Right-click TabBalanceUI.exe and choose Run as administrator. Installing the mod writes
  TABBalanceMod.dll, TABBalance.cfg and TheyAreBillions.exe.config into the game folder,
  which Windows refuses for protected folders without elevation.
  See first-run-as-administrator.txt.

Editing values
  drag the slider          steps through quantised values
  mouse wheel on the track nudge one step (Shift = 10)
  Ctrl + wheel anywhere    nudge one step
  click the number         type an exact value
  Up / Down while hovering nudge one step
  the undo arrow           revert that stat to vanilla

Saving
  Nothing is saved automatically. A gold bar appears along the bottom of the window while
  there are unsaved changes; click it, or press Ctrl+S, to write TABBalance.cfg.
  Reload discards your edits. Reset all sets every stat back to vanilla (that is itself
  an edit if the file on disk had buffs).

Presets
  The four official presets are built in. Your own presets are cfg files in the preset
  folder next to the game (or next to the exe); create one with Presets > Save as preset.

Import / export
  Export writes a valid TABBalance.cfg with a three-line comment header.
  Import compares first and tells you what the file lacks or has extra.
  You can also drag a .cfg file onto the window.
  TABBalance.en.cfg in this package has English comments and the full 594 rules; copy it
  over the game's TABBalance.cfg if you prefer an all-English file (comments only).

Shortcuts
  Ctrl+O import   Ctrl+E export   Ctrl+S save   Ctrl+P presets

Language
  Follows the system language. Force either in Settings > Auto / Chinese / EN.

Requirements
  Windows 7 or later with .NET Framework 4.x (bundled with Windows 10/11).
  Verified against They Are Billions v1.0.14.29 (64-bit) only.
"""

p = os.path.join(dist, "USER_GUIDE.txt")
io.open(p, "w", encoding="utf-8-sig", newline="\r\n").write(GUIDE_EN)

FIRST_RUN_EN = """First run: start as administrator
========================================

Why
  The first run writes three files into the game folder:

    TABBalanceMod.dll            the mod
    TABBalance.cfg               the stats config
    TheyAreBillions.exe.config   launch entry so the game loads the mod

  If the game is installed under C:/Program Files, or UAC / antivirus blocks it,
  a normal user cannot write there. You get "write failed / access denied".

How
  1. Right-click TabBalanceUI.exe
  2. Choose Run as administrator
  3. Click Settings, then Install / update mod

  You only need elevation for this once. Afterwards editing values and writing
  TABBalance.cfg works with a normal double-click.

If it still fails with elevation
  - Quit the game completely (the mod reads the config at startup)
  - Check the game folder is not read-only
  - Whitelist this one exe in your antivirus
  - Use Export first to back up, then try Save to game again

Other
  This program does not use the network, does not add startup entries and installs
  no service. It reads and writes only the game folder and
  %LOCALAPPDATA%/TABBalance (backups and settings).
"""

p = os.path.join(dist, "first-run-as-administrator.txt")
io.open(p, "w", encoding="utf-8-sig", newline="\r\n").write(FIRST_RUN_EN)

zp = os.path.join(root, "TABBalanceUI_v1.3.5.zip")
if os.path.exists(zp): os.remove(zp)
with zipfile.ZipFile(zp, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    z.write(os.path.join(dist, "TabBalanceUI.exe"), "TABBalanceUI/TabBalanceUI.exe")
    z.write(os.path.join(dist, "使用说明.txt"), "TABBalanceUI/使用说明.txt")
    z.write(os.path.join(dist, "README.md"), "TABBalanceUI/README.md")
    z.write(os.path.join(dist, "RELEASE.md"), "TABBalanceUI/RELEASE.md")
    z.write(os.path.join(dist, "SHA256.txt"), "TABBalanceUI/SHA256.txt")
    z.write(os.path.join(dist, "第一次启用请用管理员身份运行.txt"), "TABBalanceUI/第一次启用请用管理员身份运行.txt")
    z.write(os.path.join(dist, "USER_GUIDE.txt"), "TABBalanceUI/USER_GUIDE.txt")
    z.write(os.path.join(dist, "first-run-as-administrator.txt"), "TABBalanceUI/first-run-as-administrator.txt")
    z.write(os.path.join(dist, "README.zh.md"), "TABBalanceUI/README.zh.md")
    z.write(os.path.join(dist, "TABBalance.en.cfg"), "TABBalanceUI/TABBalance.en.cfg")

# 如果工作目录里有一份解压出来的副本（比如用户自己解压的 TABBalanceUI\），一并刷新
SIDECAR = os.path.join(root, "TABBalanceUI")
if os.path.isdir(SIDECAR):
    for f in os.listdir(SIDECAR):
        p2 = os.path.join(SIDECAR, f)
        if os.path.isfile(p2):
            os.remove(p2)
    for name in ("TabBalanceUI.exe", "使用说明.txt", "README.md", "README.zh.md", "USER_GUIDE.txt", "RELEASE.md", "TABBalance.en.cfg",
                 "SHA256.txt", "第一次启用请用管理员身份运行.txt", "first-run-as-administrator.txt"):
        src = os.path.join(dist, name)
        if os.path.exists(src):
            shutil.copyfile(src, os.path.join(SIDECAR, name))
    print("已同步解压副本:", SIDECAR)

print("dist:")
for f in sorted(os.listdir(dist)):
    print("  %-22s %8d" % (f, os.path.getsize(os.path.join(dist, f))))
print("zip:", os.path.getsize(zp), "bytes")
print("zip sha256:", sha256(zp))
