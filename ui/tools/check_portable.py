# -*- coding: utf-8 -*-
"""便携模式自检：把 exe 复制到一个假的游戏根目录，验证它读的是同目录的 cfg 和预设文件夹。"""
import io, os, shutil, subprocess, sys

root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
exe = os.path.join(root, "build", "TabBalanceUI.exe")
game = os.path.join(root, "build", "portable_test")
shutil.rmtree(game, ignore_errors=True)
os.makedirs(game)

# 假游戏目录：假 exe + cfg + exe 本体
with io.open(os.path.join(game, "TheyAreBillions.exe"), "w", encoding="ascii") as f:
    f.write("fake")
shutil.copyfile(exe, os.path.join(game, "TabBalanceUI.exe"))
shutil.copyfile(r"F:\dpsk\projects\tab-balance-mod\build\TABBalance.cfg",
                os.path.join(game, "TABBalance.cfg"))

# 自建预设
pd = os.path.join(game, "预设文件夹")
os.makedirs(pd)
io.open(os.path.join(pd, "TABBalance.cfg(我的测试预设)"), "w", encoding="utf-8-sig", newline="\n").write(
    "# \u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\n"
    "#  TABBalance.cfg  \u2014  \u6d4b\u8bd5\u9884\u8bbe\n"
    "#  \u9884\u8bbe\uff1a\u6211\u7684\u6d4b\u8bd5\u9884\u8bbe\n"
    "#  \u4fbf\u643a\u6a21\u5f0f\u81ea\u68c0\u7528\u7684\u81ea\u5efa\u9884\u8bbe\u3002\n"
    "# \u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\n"
    "Ranger.Life = 90\n")

print("--- \u4fbf\u643a\u6a21\u5f0f\u81ea\u68c0 ---")
raw = subprocess.run([os.path.join(game, "TabBalanceUI.exe"), "--checkload"],
                     capture_output=True).stdout
try:
    text = raw.decode("utf-8")
except UnicodeDecodeError:
    text = raw.decode("gbk", "replace")
print(text.strip())

ok = True
def need(cond, msg):
    global ok
    if not cond:
        ok = False
        print("FAIL:", msg)

lines = dict(l.split("=", 1) for l in text.strip().splitlines() if "=" in l)
lines = {k.strip(): v.strip() for k, v in lines.items()}
need(lines.get("portable") == "True", "\u6ca1\u8bc6\u522b\u4e3a\u4fbf\u643a\u6a21\u5f0f")
need(os.path.normcase(lines.get("gameDir", "")) == os.path.normcase(game), "\u6e38\u620f\u76ee\u5f55\u4e0d\u662f exe \u6240\u5728\u76ee\u5f55")
need(os.path.normcase(lines.get("source", "")) == os.path.normcase(os.path.join(game, "TABBalance.cfg")),
     "\u6ca1\u4f18\u5148\u8bfb\u53d6 exe \u540c\u76ee\u5f55\u7684 TABBalance.cfg")
need(lines.get("presets") == "5", "\u9884\u8bbe\u5e94\u4e3a 5 \u4e2a\uff08\u5b98\u65b9 4 + \u81ea\u5efa 1\uff09\uff0c\u5b9e\u9645 " + lines.get("presets", "?"))
need("\u9884\u8bbe\u6587\u4ef6\u5939" in lines.get("presetDir", ""), "\u9884\u8bbe\u76ee\u5f55\u4e0d\u5bf9")

print("PORTABLE PASS" if ok else "PORTABLE FAIL")
sys.exit(0 if ok else 1)
