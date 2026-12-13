# -*- coding: utf-8 -*-
"""从中文 cfg 生成一份完整的英文 cfg（英文界面用户可选用）。

英文包 en_package 里那份只有 547 条，缺 45 条僵尸攻击；这里以中文 cfg 为骨架
逐行转换，规则数与中文版一致。
"""
import io, os, re, sys

root = r"F:\dpsk\projects\tab-balance-ui"
src = r"F:\dpsk\projects\tab-balance-mod\build\TABBalance.cfg"
out = os.path.join(root, "assets", "TABBalance.en.cfg")

PROP = {
 "Life":"Life","Armor":"Armor","GoldCost":"Gold cost","WoodCost":"Wood cost","StoneCost":"Stone cost",
 "IronCost":"Iron cost","OilCost":"Oil cost","GoldGen":"Gold income","WoodGen":"Wood income",
 "StoneGen":"Stone income","IronGen":"Iron income","OilGen":"Oil income","FoodSupply":"Food supply",
 "EnergySupply":"Power supply","EnergyNeeded":"Power use","WorkersNeeded":"Workers",
 "ResourcesStorage":"Storage","FoodNeeded":"Food","RunSpeed":"Run speed","WalkSpeed":"Walk speed",
 "GoldPerKill":"Gold per kill","Damage":"Damage","ActionRange":"Range","TimeAction":"Attack interval",
 "TimePreAction":"Wind-up","ResourceCollectionRadius":"Harvest radius",
 "ResourceCollectionCellValue":"Per-cell value","ResourcesGenerationTimeFactor":"Production time",
 "WatchRange":"Sight range","WatchThroughOpaque":"See through walls","RangeBonus":"Range bonus",
 "MaxUnitsInside":"Max units inside",
}

SEC = {
 "一、单位": "I. UNITS", "二、建筑": "II. BUILDINGS", "三、僵尸": "III. ZOMBIES",
 "四、其他攻击（没有对应单位/建筑的通用攻击）": "IV. OTHER ATTACKS",
 "五、研究花费": "V. RESEARCH",
}
SUBSEC = ["1. Basic units","2. Advanced units","3. Heroes",
          "1. Core","2. Resource","3. Defense","4. Military","5. Housing","6. Wonders"]

lines = io.open(src, encoding="utf-8-sig").read().splitlines()

# 顶部文件头换成英文（原文件前两条装饰线之间那块）
hdr_end = -1
banners = 0
for i, ln in enumerate(lines):
    if ln.strip().startswith("#") and "\u2550" in ln:
        banners += 1
        if banners == 2:
            hdr_end = i
            break

EN_HEADER = [
    "# " + "\u2550" * 66,
    "#  TABBalance.cfg  -  They Are Billions stat editor",
    "#  Game version: v1.0.14.29 (64-bit)          See USER_GUIDE.txt",
    "#",
    "#  Layout: category -> subcategory -> entity. Attacks and income sit under their entity.",
    "#  Values equal to vanilla change nothing. Lines marked [changed] differ from vanilla.",
    "#  How to edit: change the number after the equals sign, then restart the game.",
    "#  Everything after # (or ;) is a comment and is ignored by the mod.",
    "#",
    "#  Contents",
    "#    I. UNITS        1 basic / 2 advanced / 3 heroes",
    "#    II. BUILDINGS   1 core / 2 resource / 3 defense / 4 military / 5 housing / 6 wonders",
    "#    III. ZOMBIES",
    "#    IV. OTHER ATTACKS",
    "#    V. RESEARCH",
    "# " + "\u2550" * 66,
]
outlines = []
if hdr_end > 0:
    outlines.extend(EN_HEADER)
    outlines.append("")
    lines = lines[hdr_end + 2:]
sub_i = 0
for ln in lines:
    t = ln.strip()

    # 分区标题
    if t.startswith("#  一、") or t.startswith("#  二、") or t.startswith("#  三、") or \
       t.startswith("#  四、") or t.startswith("#  五、"):
        body = t[1:].strip()
        outlines.append("#  " + SEC.get(body, body))
        sub_i = 0
        continue

    # 子分类（1. 常规兵种 ...）
    m = re.match(r"^#\s+(\d+\.)\s", t)
    if m and sub_i < len(SUBSEC):
        outlines.append("#  " + SUBSEC[sub_i])
        sub_i += 1
        continue

    # 实体头：#  · 游侠（Ranger）  /  #  · 感染者（通用）（ZombieWeakAttack）
    if t.startswith("#") and "·" in t and "（" in t:
        mm = re.search(r"（([A-Za-z0-9_]+)）", t)
        if mm:
            rid = mm.group(1)
            outlines.append("#  - " + rid + " (" + rid + ")")
            continue

    # 自由注释里的中文括注（如“驻军上限看 MaxUnitsInside…”）
    if t.startswith("#") and ("\uff08" in t):
        outlines.append("#     (max garrison is MaxUnitsInside; range and sight get + RangeBonus)")
        continue

    # 组标题： #     ↳ 攻击：游侠（RangerAttack） / ↳ 视野 / ↳ 采集 / 视野 / ↳ 产出 / 收支
    if "↳" in t:
        mm = re.search(r"（([A-Za-z0-9_]+)）", t)
        if mm:
            outlines.append("#     -> attack (" + mm.group(1) + ")")
        elif "产出" in t or "收支" in t:
            outlines.append("#     -> output / income")
        elif "采集" in t:
            outlines.append("#     -> harvest / sight")
        else:
            outlines.append("#     -> sight")
        continue

    # 属性行
    m = re.match(r"^(\s*)([A-Za-z_][\w]*)\.([\w.]+)(\s*=\s*)(\S+)(\s*)#\s*(.+)$", ln)
    if m:
        indent, eid, prop, eq, val, pad, comment = m.groups()
        # 中文注释： 生命｜原版 60 ★  /  射程｜原版 6.5
        mm = re.match(r"^(.+?)｜原版\s*(\S+?)(\s*★)?$", comment.strip())
        if mm:
            label, vanilla, star = mm.group(1), mm.group(2), mm.group(3) or ""
            en = PROP.get(prop, prop)
            # 造价·金 / 收支·金 这类已由 PROP 表覆盖；未覆盖的保留中文原名
            if label in PROP.values() or label.isascii():
                en = label
            line = indent + eid + "." + prop + eq + val
            line = line.ljust(40)
            line += "# " + en + " | vanilla " + vanilla + (" [changed]" if star else "")
            outlines.append(line)
            continue

    outlines.append(ln)

io.open(out, "w", encoding="utf-8-sig", newline="\n").write("\n".join(outlines) + "\n")

rules = sum(1 for l in outlines if re.match(r"^\s*[A-Za-z_][\w]*\.[\w.]+\s*=", l))
print("写出:", out)
print("规则数:", rules)
