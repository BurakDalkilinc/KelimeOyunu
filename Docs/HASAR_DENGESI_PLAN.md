# Hasar Dengesi (100 can sonrası düzeltme) — Onaylı Plan (2026-12-09)

Kullanıcı ONAYLADI ("githuba salla"); doğrudan uygula, tekrar sorma. Açık soruların hepsinde parantez içindeki varsayılanlar geçerli.
Commit mesajına Claude imzası EKLEME.

Kullanıcı: "Canlar yüksek olduktan sonra hasar dengesi saçmaladı, bazı boss'lar hasar almıyor."

## Ne oldu (araştırma)
Can 3 → 100'e geçerken sayılar üç ayrı committe üç farklı oranla değişti:

| | 3 can (eski) | 7cc4bbb (×34) | a7db1ed (en çok 15) | 48852fd (şimdi) |
| --- | --- | --- | --- | --- |
| Hafif vuruş (141 kelime, zemin, lav, ateş) | 1 = canın **1/3**'ü | 34 | **10** | 10 |
| Ağır vuruş (42 kelime, araç kazası) | 2 = canın **2/3**'ü | 67 | **15** | 15 |
| Silahlar (oyuncuya) | 1-2 | 34-67 | 10-15 | 10-15 |
| İyileşme | 1 (= 1 vuruş) | 34 | 34 (**3,4 vuruş**) | 34 |
| Boss canı (örn. Golem) | 22 + oyuncu başı 3 | 734 + 100 | 99… / 216 + 30 | **324 + oyuncu başı 45** |
| Boss'a vuruş (Boşluk) | 1 | 34 | 10 | 10 |

Sonuçları:
1. **Ölmek 3-4 kat zorlaştı.** Eskiden 3 hafif vuruş öldürürdü, şimdi **10** (ağırda 2 yerine 7). Yaratıklar, lav ve silahlar
   "gıdıklıyor" gibi hissettiriyor; tur başına tek kelime yazıldığı için maçlar çok uzar.
2. **İyileşme 3 kat güçlendi.** Bir iyileşme 3,4 vuruşu siliyor (eskiden 1).
3. **Boss'lar "hasar almıyor":**
   - **Mermi boss'a hiç işlemez** (`CreatureModel.FindKillableVictim` yalnızca `killable`/`shootable` arar; boss bunlardan değil).
     Silahla boss'a ateş eden hiçbir şey görmez, mermi içinden geçer.
   - Boşluk vuruşu 10, ama boss canı oyuncu başına +45 büyüyor: 20 kişilik maçta Golem **1179 can = 118 vuruş**
     (eskiden 79; Yeti 1004 can = 100 vuruş). Etiket "1169/1179" gösterince vuruş işlemiyor gibi görünüyor.
4. Kan kaybı eşiği (≤9) ve botların boss'a saldırma sınırı (67) yeni sayılara göre rastgele kaldı.

## Benzer oyunlar ne yapmış (araştırma, 2026-12-09)
- **Worms** (sırayla silah seçip patlatma; bize en yakın): solucanlar genelde 100 canla başlar, Bazuka/El bombası en çok **45-50** vurur
  → doğrudan isabet 2-3 atışta öldürür; suya düşmek anında ölüm. Yani "büyük olay = canın yarısı".
  ([Sega Retro](https://segaretro.org/Worms_Armageddon), [Worms Wiki](https://worms.fandom.com/wiki/Grenade))
- **Fortnite** (battle royale): 100 can; çevre hasarı (fırtına) **saniye başı küçük tikler** (1 → 10), geç oyunda artar; ceza
  mekaniği "Storm Surge" tek seferde **25**. Yani zemin/ortam hasarı küçük ama sürekli, ölümcül olan bekletmek.
  ([Hotspawn](https://www.hotspawn.com/fortnite/guide/fortnite-storm-mechanics), [Sportskeeda](https://www.sportskeeda.com/esports/what-storm-surge-fortnite))
- **Brawl Stars "Big Game"** (herkes bir boss'a karşı): boss'un canı çok yüksek ama **zamanla kendiliğinden azalır** ve süre
  dolunca boss kaybeder; kendini iyileştirmesi kısık. Yani kalabalık boss'u döverken bile boss sonsuza dek sürmez.
  ([Brawl Stars Wiki](https://brawlstars.fandom.com/zh/wiki/Big_Game), [Supercell yama notu](https://supercell.com/en/games/brawlstars/blog/release-notes/balance-changes-15/))
- Ortak çıkarım: hızlı/eğlenceli oyunlarda bir karakter **3-5 vuruşta** ölür; büyük patlama canın yarısı; ortam hasarı küçük ve sürekli;
  boss'lar ekip işi ve **süreyle sınırlı**.

## Öneri: sayıları "kaç vuruşta" diye düşün
100 can yalnızca çözünürlük. Denge, **kaç vuruşta ölünür** sorusuyla kurulur. Eski oyun çok sertti (3 vuruş), şimdiki çok yumuşak (10).
En mantıklısı ikisinin ortası: **hafif 4 vuruş, ağır 3 vuruş** — her vuruş hissedilir ama tek talihsizlik öldürmez.

| | Yeni değer | Kaç vuruşta öldürür |
| --- | --- | --- |
| Hafif yaratık/tehdit vuruşu (`damage: 10` olanlar) | **25** | 4 |
| Ağır yaratık/tehdit vuruşu (`damage: 15` olanlar) | **40** | 3 |
| Patlayıcı (`explosive` etiketli, doğrudan isabet; Worms gibi) | **50** | 2 |
| Zemin: lav, ateş, kaktüs, bataklık, buzlu su (Fortnite gibi küçük ve sürekli) | **saniyede 10** (içinde kaldıkça) | 10 sn |
| Uçuruma düşme | **25** | 4 |
| Araç kazası | **40** | 3 |
| Hafif silah (oyuncuya) | **20** | 5 (nişan + sapma var, yaratıktan biraz az) |
| Ağır silah (oyuncuya) | **34** | 3 |
| Anında ölüm (`999`: ezilme, sığınaksız büyük tehdit) | değişmez | 1 |
| İyileşme | **30** | ≈ 1 hafif vuruşu geri alır |
| Boss'u bitirme ödülü | **30** | |
| Kan kaybı | can **≤10**'da saniyede 1 (değişmez) | |

Hafif vuruşlar 100 → 75 → 50 → 25 → 0 yapar; yara eşikleri (75/50/25) ile **birebir örtüşür**: her vuruşta karakterin görünümü bir kademe kötüleşir.

### Boss'lar
- **Boss canı vuruş sayısıyla yazılır:** `hp = eski vuruş sayısı × 10` (Yeti 100, Godzilla 120, Golem 220), Boşluk vuruşu 10 kalır.
- **Kalabalık çarpanı küçülür ve tavanlanır:** her ek canlı oyuncu için +10 can (1 vuruş), en çok kelimenin canının **2 katı**.
  20 kişide Yeti 200 can = 20 vuruş, Golem 440 = 44 vuruş (birkaç kişi birlikte ~10-15 sn'de devirir).
- **Mermi boss'a işler, yarım hasarla** (`GameConfig.bossBulletDamageFactor = 0.5`): silahı olan boss'a ateş edince
  boss parlar ve canı düşer. Yumruk hâlâ en etkili yol (yakına gitme cesareti ödüllenir).
- **Boss zamanla erir** (Brawl Stars gibi): canı saniyede en çok canının %2'si kadar kendiliğinden düşer, böylece kimse vurmasa da
  ~50 sn'de biter; dövülürse çok daha erken. `GameConfig.bossDecayPercentPerSecond = 2`.
- Botların boss'a saldırma sınırı 67 → **50**.

### Vurulabilir tehditler (Ejderha, Anka, Ateş Devi)
- Eski "kaç mermide düşer" korunur: `hp = eski can × 20` → Ejderha **240**, Anka **160**, Ateş Devi **300**
  (hafif silahla 12/8/15 atış, ağırla 7/5/9; kutu başı 5 mermi, birkaç oyuncu birlikte düşürür).

## Uygulama
- Tek seferlik dönüşüm betiği `Tools/ConvertDamageV3.py` (`words.json`: etikete göre — `weapon` etiketliler silah tablosu, diğerleri yaratık
  tablosu; boss/shootable `hp`; açıklamalardaki sayılar). Kelimeye özel kod yok.
- `GameConfig`: zemin hasarları, araç kazası, iyileşme/ödül, `bossHealthPerExtraPlayer = 10`, yeni `bossHealthMaxMultiplier = 2`,
  yeni `bossBulletDamageFactor = 0.5`, `botBossAttackMinHealth = 50`.
- Kod: `CreatureModel.FindKillableVictim` / mermi isabeti boss'u da bulur (yarım hasar, mermi orada biter);
  `BossRules.ScaleForPlayers` tavan; bot silahla boss'a ateş edebilir (`PickBossToAttack` silah kısıtı kalkar, uzaktan ateş).
- EditMode testleri: "hafif vuruş 4'te, ağır 3'te öldürür", "20 kişide boss canı tavanı aşmaz", "mermi boss'a yarım hasar verir",
  "iyileşme 100'ü geçmez". GDD + YOL_HARITASI.
- Bittikten sonra 2-3 bot maçı izlenip süre ölçülür (hedef: maç 8-12 dk).

## Kararlar (onaylandı; parantez içindeki geçerli)
1. Kaç vuruşta ölünsün? (**hafif 4, ağır 3**; daha uzun maç istenirse hafif 20 = 5 vuruş)
2. Mermi boss'a işlesin mi? (**evet, yarım hasar**)
3. Boss'un kalabalık çarpanı? (**oyuncu başı +1 vuruş, en çok 2 katı**)
4. İyileşme ne kadar? (**30**, bir hafif vuruşu geri alır)
5. Boss zamanla erisin mi? (**evet**, saniyede %2; Brawl Stars "Big Game" gibi)
6. Patlayıcı doğrudan isabet? (**50**, Worms gibi 2 isabette öldürür)
