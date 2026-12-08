# -*- coding: utf-8 -*-
"""Tek seferlik dönüşüm: hasar dengesi v3 (Docs/HASAR_DENGESI_PLAN.md).

100 can ölçeğinde denge "kaç vuruşta ölünür" diye kurulur:
- Yaratık/tehdit: hafif 10 -> 25 (4 vuruş), ağır 15 -> 40 (3 vuruş).
- "explosive" etiketli doğrudan isabet (10/15) -> 50 (2 vuruş, Worms gibi).
- "weapon" etiketli (oyuncuya): hafif 10 -> 20, ağır 15 -> 34.
- Zemin hasarı ("fire" + "area"/"map_wide": lav, napalm, ejderha ateşi) saniyede 10 kalır.
- 999 (anında ölüm) ve 0 değişmez.
- İyileşme ("heal") 34 -> 30.
- Boss canı: eski vuruş sayısı x 10 (yaklaşık hp / 15 yuvarlanır; Yeti 100, Godzilla 120, Golem 220).
- Vurulabilir tehdit ("shootable") canı: eski can x 20 (yaklaşık hp / 10; Ejderha 240, Anka 160, Ateş Devi 300).
Açıklamalardaki sayılar da çevrilir; satır düzeni korunur. Kelimeye özel kural yok, her şey etiketten.
İkinci kez çalıştırılırsa bir şey yapmaz.

Kullanım: python Tools/ConvertDamageV3.py
"""
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
WORDS = os.path.join(ROOT, "Assets", "Resources", "Data", "words.json")

CREATURE = {10: 25, 15: 40}
WEAPON = {10: 20, 15: 34}
EXPLOSIVE = 50
OLD_HEAL, NEW_HEAL = 34, 30


def new_damage(damage, tags):
    if damage not in (10, 15):
        return damage
    if "weapon" in tags:
        return WEAPON[damage]
    if "fire" in tags and ("area" in tags or "map_wide" in tags):
        return damage  # Zemin: saniyede 10
    if "explosive" in tags:
        return EXPLOSIVE
    return CREATURE[damage]


def new_hp(hp, tags):
    if "boss" in tags:
        return int(round(hp / 15.0)) * 10
    if "shootable" in tags:
        return int(round(hp / 10.0)) * 20
    return hp


def convert_text(text, old_dmg, dmg, old_hp, hp, has_heal, has_bar):
    if dmg != old_dmg:
        text = re.sub(r"(?<![\d+/])%d(?=('er)? (can|health|hasar|damage)\b)" % old_dmg, str(dmg), text)
    if has_heal or has_bar:
        text = re.sub(r"(?<![\d])%d(?= (can|health)\b)" % OLD_HEAL, str(NEW_HEAL), text)
    if has_bar and hp != old_hp:
        text = re.sub(r"(?<![\d])%d(?![\d])" % old_hp, str(hp), text)
        hits = hp // 10
        text = re.sub(r"\b\d+(?= (vuruş|hits)\b)", str(hits), text)
    return text


def convert_line(line):
    if not re.search(r'"id":\s*"([^"]+)"', line):
        return line
    entry = json.loads(line.strip().rstrip(","))
    tags = entry.get("tags") or []
    stats = entry.get("stats") or {}
    old_dmg = int(stats.get("damage") or 0)
    dmg = new_damage(old_dmg, tags)
    old_hp = int(stats.get("hp") or 0)
    hp = new_hp(old_hp, tags) if old_hp > 0 else 0
    has_heal = int(stats.get("heal") or 0) == OLD_HEAL
    has_bar = old_hp > 0 and ("boss" in tags or "shootable" in tags)

    def number(field, value):
        nonlocal line
        line = re.sub(r'("%s":\s*)(\d+)' % field, lambda m: m.group(1) + str(value), line, count=1)

    if dmg != old_dmg:
        number("damage", dmg)
    if has_bar and hp != old_hp:
        number("hp", hp)
    if has_heal:
        number("heal", NEW_HEAL)
    for field in ("description", "descriptionEn"):
        old = entry.get(field)
        if old:
            new = convert_text(old, old_dmg, dmg, old_hp, hp, has_heal, has_bar)
            if new != old:
                line = line.replace(json.dumps(old, ensure_ascii=False)[1:-1], json.dumps(new, ensure_ascii=False)[1:-1], 1)
    return line


def main():
    with open(WORDS, encoding="utf-8") as f:
        raw = f.read()
    data = json.loads(raw)
    if any((w.get("stats") or {}).get("heal") == NEW_HEAL for w in data["words"]):
        print("words.json zaten çevrilmiş (iyileşme 30); bir şey yapılmadı.")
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
