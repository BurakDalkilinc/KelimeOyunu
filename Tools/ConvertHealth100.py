# -*- coding: utf-8 -*-
"""Tek seferlik dönüşüm: 3 candan 100 cana geçiş (Docs/CAN_VE_YARA_PLAN.md).

words.json'daki hasar, iyileşme ve yaratık canlarını yeni ölçeğe çevirir; denge aynı kalır:
  hasar 1 -> 34, 2 -> 67, 99 (anında ölüm) -> 999;  heal 1 -> 34;  yaratık canı (hp) n -> ceil(n * 100 / 3).
Açıklamalardaki sayılar da çevrilir ("1 can" -> "34 can", "2 lives" -> "67 health", "(12 can)" -> "(400 can)").
Dosyanın satır düzeni korunur (her kelime bir satır). İkinci kez çalıştırılırsa bir şey yapmaz (zaten çevrilmişse durur).

Kullanım: python Tools/ConvertHealth100.py
"""
import json
import math
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
WORDS = os.path.join(ROOT, "Assets", "Resources", "Data", "words.json")

DAMAGE = {1: 34, 2: 67, 99: 999}
HEAL = {1: 34}


def convert_hp(n):
    return int(math.ceil(n * 100 / 3))


def convert_damage(n):
    return DAMAGE.get(n, n)


def convert_text(text, hp_map):
    # Yaratık canı: "(12 can)", "12 HP"
    for old, new in hp_map.items():
        text = re.sub(r"\b%d (can|HP)\b" % old, lambda m: "%d %s" % (new, m.group(1)), text)
    # Oyuncu canı (Türkçe): "1 can", "+1 can", "2 can"
    text = re.sub(r"(?<![\d])([12]) can\b", lambda m: "%d can" % convert_damage(int(m.group(1))), text)
    # İngilizce: "1 life", "2 lives" -> "34 health", "67 health"
    text = re.sub(r"(?<![\d])([12]) (life|lives)\b", lambda m: "%d health" % convert_damage(int(m.group(1))), text)
    return text


def convert_line(line):
    m = re.search(r'"id":\s*"([^"]+)"', line)
    if not m:
        return line
    entry = json.loads(line.strip().rstrip(","))
    stats = entry.get("stats") or {}
    hp = stats.get("hp")
    hp_map = {int(hp): convert_hp(int(hp))} if isinstance(hp, (int, float)) and hp > 0 else {}

    def number(field, mapper):
        nonlocal line
        line = re.sub(r'("%s":\s*)(\d+)' % field, lambda mm: mm.group(1) + str(mapper(int(mm.group(2)))), line, count=1)

    if "damage" in stats:
        number("damage", convert_damage)
    if "heal" in stats:
        number("heal", lambda n: HEAL.get(n, n))
    if hp_map:
        number("hp", convert_hp)
    for field in ("description", "descriptionEn"):
        old = entry.get(field)
        if old:
            new = convert_text(old, hp_map)
            if new != old:
                line = line.replace(json.dumps(old, ensure_ascii=False)[1:-1], json.dumps(new, ensure_ascii=False)[1:-1], 1)
    return line


def main():
    with open(WORDS, encoding="utf-8") as f:
        raw = f.read()
    data = json.loads(raw)
    if any((w.get("stats") or {}).get("damage") in (34, 67, 999) for w in data["words"]):
        print("words.json zaten 100 can ölçeğinde; bir şey yapılmadı.")
        return 0
    lines = raw.split("\n")
    out = [convert_line(l) for l in lines]
    result = "\n".join(out)
    json.loads(result)  # Bozulmadığından emin ol
    with open(WORDS, "w", encoding="utf-8", newline="") as f:
        f.write(result)
    changed = sum(1 for a, b in zip(lines, out) if a != b)
    print("Çevrilen satır:", changed)
    return 0


if __name__ == "__main__":
    sys.exit(main())
