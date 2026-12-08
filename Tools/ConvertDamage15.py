# -*- coding: utf-8 -*-
"""Tek seferlik dönüşüm: bir vuruş en çok 15 can götürsün (100 can ölçeğinde).

words.json'daki hasarları küçültür: 34 -> 10 (hafif vuruş), 67 -> 15 (ağır vuruş); 999 (anında ölüm: araçla ezilme,
atom bombası gibi sığınaklı büyük tehditler) değişmez. Boss ve vurulabilir yaratık canları (hp) vuruşlarla aynı oranda
küçülür (n -> ceil(n * 10 / 34)), yani onları kesmek için gereken vuruş sayısı aşağı yukarı aynı kalır.
İyileşme (heal) değişmez. Açıklamalardaki hasar ve can sayıları da çevrilir. Satır düzeni korunur.
İkinci kez çalıştırılırsa bir şey yapmaz.

Kullanım: python Tools/ConvertDamage15.py
"""
import json
import math
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
WORDS = os.path.join(ROOT, "Assets", "Resources", "Data", "words.json")

DAMAGE = {34: 10, 67: 15}


def convert_hp(n):
    return int(math.ceil(n * 10 / 34))


def convert_text(text, damage, hp_map):
    for old, new in hp_map.items():
        text = re.sub(r"(?<![\d])%d(/| can| HP| health)" % old, lambda m: "%d%s" % (new, m.group(1)), text)
        text = re.sub(r"/%d\b" % old, "/%d" % new, text)
    if damage in DAMAGE:
        new = DAMAGE[damage]
        # Yalnızca kaybetme bağlamı: "34 can götürür", "loses 34 health"; "+34 can" (ödül/iyileşme) dokunulmaz
        text = re.sub(r"(?<![\d+])%d (can|health)\b" % damage, lambda m: "%d %s" % (new, m.group(1)), text)
    return text


def convert_line(line):
    if not re.search(r'"id":\s*"([^"]+)"', line):
        return line
    entry = json.loads(line.strip().rstrip(","))
    stats = entry.get("stats") or {}
    damage = int(stats.get("damage") or 0)
    hp = stats.get("hp")
    hp_map = {int(hp): convert_hp(int(hp))} if isinstance(hp, (int, float)) and hp > 0 else {}

    def number(field, mapper):
        nonlocal line
        line = re.sub(r'("%s":\s*)(\d+)' % field, lambda mm: mm.group(1) + str(mapper(int(mm.group(2)))), line, count=1)

    if damage in DAMAGE:
        number("damage", lambda n: DAMAGE.get(n, n))
    if hp_map:
        number("hp", convert_hp)
    for field in ("description", "descriptionEn"):
        old = entry.get(field)
        if old:
            new = convert_text(old, damage, hp_map)
            if new != old:
                line = line.replace(json.dumps(old, ensure_ascii=False)[1:-1], json.dumps(new, ensure_ascii=False)[1:-1], 1)
    return line


def main():
    with open(WORDS, encoding="utf-8") as f:
        raw = f.read()
    data = json.loads(raw)
    if not any((w.get("stats") or {}).get("damage") in DAMAGE for w in data["words"]):
        print("words.json zaten çevrilmiş (hasar en çok 15); bir şey yapılmadı.")
        return 0
    lines = raw.split("\n")
    out = [convert_line(l) for l in lines]
    result = "\n".join(out)
    json.loads(result)
    with open(WORDS, "w", encoding="utf-8", newline="") as f:
        f.write(result)
    print("Çevrilen satır:", sum(1 for a, b in zip(lines, out) if a != b))
    return 0


if __name__ == "__main__":
    sys.exit(main())
