# Oyun Tasarım Dokümanı (GDD)

## Özet
- **Tür:** Çok oyunculu parti oyunu, son kalan kazanır. PC / Steam.
- **Oyuncu:** 4–20, eksikleri botlar doldurur.
- **Maç süresi hedefi:** 10–15 dakika.
- **Kelime sayısı:** 208 (`Assets/Resources/Data/words.json`).

## Tur akışı
1. **Zar (2 sn):** Hayattaki oyunculardan biri seçilir. Animasyon herkesin ekranının üstünde.
   - Seçilme ağırlığı = 1 + 0,5 × (üst üste kaç tur seçilmedi). Seçilen oyuncunun sayacı sıfırlanır. Elenenler seçilmez.
   - HUD'da oyuncunun bir sonraki zardaki seçilme şansı yüzde olarak görünür ("Seçilme şansın: %12" = kendi ağırlığı / hayattakilerin toplam ağırlığı). Elenince gizlenir.
2. **Yazma (10 sn):** Seçilen oyuncunun yazı kutusu açılır, karakteri durur. Diğerleri hareket edebilir.
   - Saldırı kelimesiyse yazan kişi, kelime kabul edildikten sonra 3 sn içinde fareyle bir oyuncuya tıklayarak hedef seçer. Süre dolarsa rastgele bir rakip seçilir; botlar rastgele seçer. Kimse kendini hedefleyemez.
   - Süre biterse tur yanar.
3. **Sonuç (15–20 sn):** Kelime ortaya çıkar. Global tehditse çözümü de haritada belirir. Herkes gerçek zamanlı kaçar.
4. **Eleme:** Canı biten oyuncu hayalet olur.
5. Tek kişi kalana kadar 1'e dön.
6. **Maç sonu:** son kalan kazanır ve o andan itibaren dokunulmaz olur (hasar almaz, lava/uçuruma düşmez); sahada kalan yaratık ve tehditler sonucu değiştiremez.

## Temel değerler (başlangıç, `GameConfig`'te ayarlanır)
| Ayar | Değer |
| --- | --- |
| Başlangıç canı | 100 (ekranda sayı yazmaz; ne kadar yaralı olduğun karakterin üstündeki yaralardan anlaşılır) |
| Yazma süresi | 10 sn |
| Sonuç/kaçış süresi | 15–20 sn (kelimeye göre) |
| Global tehdit uyarı süresi | en az 5 sn |
| Kule/mağara/ev sayısı | kelimedeki sayı 8 oyuncu içindir; hayattaki oyuncu sayısıyla orantılı çoğalır/azalır (en az 1; `zoneReferencePlayers`) |
| Sığınak kapasitesi | hayattaki oyuncuların yarısı (aşağı yuvarla, en az 1) |
| Zar: seçilmeme bonusu | her seçilmeyen tur için +0,5 ağırlık (`diceBonusPerMissedTurn`) |
| Harita | 34 × 19 birim (20 oyuncu için geniş) |
| Kamera | Oyuncuyu yakından izler (384×216 piksel görüş, arenanın dışını göstermez). Hedef seçerken ve çözüm alanı (sığınak, kule, mağara, ev) çıkınca tüm arenayı gösterir (640×360) |
| Yanma süresi | ateşten hasar alınca 2,5 sn yanar (`burnSeconds`) |
| Kömürleşme | her ateş hasarında +0,35 (1 = simsiyah, azalmaz; `charPerFireHit`) |
| Boss canı | kelimenin canı (yoksa 100) + her ek canlı oyuncu için 10 (`bossHealthPerExtraPlayer`), en çok kelimenin canının 2 katı (`bossHealthMaxMultiplier`); saniyede canının %2'si kadar erir (`bossDecayPercentPerSecond`) |
| Boss vuruş bekleme süresi | oyuncu 0,5 sn, bot 1,5 sn (`bossHitCooldownSeconds`, `botBossHitCooldownSeconds`) |
| Araç (kelime yazmıyorsa) | hız 9 birim/sn, süre 8 sn, ezme yarıçapı 0,6 birim; patlama yarıçapı 2 birim, hasarı 2 |

## Kurallar
- Zar sadece kimin yazacağını seçer; uzun süredir seçilmeyenin şansı artar (adalet için).
- Bir kelime ve eş anlamlıları maçta bir kez kullanılır.
- Global tehdit = haritada çözüm de çıkar.
- **Yazan hasar almaz:** yazma aşaması süresince (kelimeyi gönderene ya da süre dolana kadar) yazan oyuncu dokunulmazdır: yaratık, mermi, tehdit, lav, uçurum, ateş hiçbiri işlemez, elenmez (yazarken kaçamadığı için). Zar aşamasında ve kelime gönderildikten sonra koruma yoktur. Host'ta `TurnManager` açıp kapatır (`PlayerState.IsWriting`).
- Bilinmeyen kelime (sözlükte yok) kabul edilmez, sonuçlar host'ta hesaplanır:
  - Benzeri varsa (ad, eş anlamlı, İngilizce ad; Damerau-Levenshtein mesafesi; 3-4 harfte 1, 5-8 harfte 2, daha uzunda 3 hata; `GameConfig` "Kelime önerisi") kutuda "**Ejderha** mı demek istedin? (Enter: evet)" çıkar. Yazı değişmeden Enter → önerilen kelime gönderilir (host yine doğrular); bir harf yazılırsa öneri kaybolur. Bu maçta kullanılmış ya da yasaklı kelime önerilmez; eşitlikte az hata, sonra dosya sırası.
  - Benzeri yoksa kutu kırmızı sallanır: "Böyle bir kelime yok, tekrar yaz!"
  - Her iki durumda süre akmaya devam eder; süre biterse tur yanar. Botun kelimesi kalmazsa yazdığı reddedilir, tur yanar.
- Kelime zarı: yazı kutusunun sağında ayrı bir zar (sıra zarlarından farklı). Sıra sendeyken tıklayınca kutuya bu maçta kullanılmamış rastgele bir kelime harf harf yazılır; o kadar. Kelimeyi oyuncu gönderir, değiştirir ya da siler; istediğin kadar atabilirsin, süre harcamaz, ceza yok. Büyük tehditler varsayılan olarak çıkmaz (`wordDiceIncludeGlobal`). Gönderilen kelime normal yazılmış gibi sayılır (defter, başarımlar). Zar kelimenin gücünü belirlemez.
- Alan etkili saldırılar (ör. Yumruk): yerde uyarı alanı çıkar (hedefin o anki yerinde, hedefi takip etmez), uyarı süresi dolunca alandaki herkese vurur, yazan dahil. Fırlatma (knockback) kısa süreye yayılır.
- Gecikmeli patlayıcılar (ör. Bomba, explosive): hedefin 1,5 birim yanına düşer, fitil süresince ekranda geri sayım görünür, süre dolunca yarıçapındaki herkese hasar verir (fırlatmaz). Fitil süresinde alandan çıkılarak kaçılır.
- Tuzaklar (ör. Muz kabuğu, trap): hedefin 2 birim yanına düşer ve yerinde bekler (15 sn). Yarıçapına kim basarsa (hedef, yazan ya da başkası) kayar ve tuzak kaybolur (tek kullanımlık). Botlar tuzakları görmez, onlardan kaçmaz.
- Koruma kelimeleri yazana uygulanır: Kalkan (bir sonraki hasarı engeller, en çok 30 sn), Can (30 can, başlangıç canını aşmaz), Görünmezlik (6 sn saldırı kelimesinin hedefi seçilemez, peşindeki yaratıklar bırakmaz), Kanat (5 sn uçma: hız ×1,2, yerdeki yaratıkların temasından ve tuzaklardan etkilenmez; alan vuruşları, patlamalar ve uçan yaratıklar yine etkiler).
- Global tehdit akışı: kelime kabul edilince uyarı süresi başlar (en az 5 sn, atom bombası 8 sn), ekranın üstünde alarm ("ATOM BOMBASI! Sığınağa gir! (5 sn)") çıkar ve haritada çözüm alanları belirir. Alanın kapasitesi sınırlıdır: içeridekiler arasında merkeze en yakın olanlar önce girer, önce girenin yeri korunur. Sığınak kapasitesi hayattaki oyuncuların yarısı (aşağı yuvarla, en az 1). Süre dolunca etki başlar; alanın dışında kalan ve kapasiteye sığmayan herkes etkilenir. Kalkan atom bombasını bir kez engeller. Botlar uyarıda en yakın boş alana koşar.
- Tsunami: 5 sn uyarıdan sonra arenanın rastgele bir kenarından saniyede 4 birim hızla dev dalga gelir; önü geçtiği herkes elenir (kalkan bir kez engeller). Kule sayısı oyuncu sayısına bağlıdır (8 oyuncuda 3, 20 oyuncuda 8; her biri 3 kişi alır); kuledekiler kurtulur.
- Meteor yağmuru: haritada sığınak yoktur; 12 sn boyunca 30 meteor eşit aralıkla düşer. Her meteor önce yerde 1,5 sn bir gölge gösterir (yarıçap 1,5), sonra gölgedeki herkese 1 hasar verir. Meteorların bir kısmı (%40) rastgele bir oyuncunun yakınına, kalanı rastgele yere düşer. Çözüm gölgeleri görüp kaçmaktır; kalkan bir meteoru engeller.
- Yaratık tehditleri (Zombi sürüsü, Ejderha): sürülerde uyarı süresi beklenmez, yaratıklar hemen görünür. Ateşli tek yaratıkta (`fire` etiketi: Ejderha, Anka kuşu, Ateş devi) önce uyarı süresi işler (Ejderhada 7 sn; mağaralar hemen çıkar, oyuncular koşar), süre bitince yaratık haritanın kenarından girer. Her yaratık en yakınındaki oyuncuya saldırır (hedefi ölünce ya da başka biri belirgin şekilde yaklaşınca en yakına geçer; görünmezlik alan oyuncular hedef alınamaz) ve yaklaşık 10 sn sürer. Zombi sürüsü: kenarlardan 20 zombi (hız 2,5, saniyede 1 hasar, ilk vuruşlar en çok 4 sn kademeli). Ejderha: uçan tek yaratık (hız 3,6, oyuncudan belirgin yavaş), yarıçapı 2 olan alanındaki herkese saniyede 1 ateş hasarı verir; 8 oyuncuya 3 mağara × 4 kişi. Evler ve mağaralar isteğe bağlı sığınaktır: içindekilere yaratıklar vuramaz, ama girmek zorunlu değildir. Çözüm alanı tehdidin bütün hasar türlerinden korur: mağaradakine ejderhanın ateş alanı da, yerde kalan ateş de işlemez, üstünde alev varsa mağaraya girince söner. Evdeki/mağaradaki bot tehlike görse de yerinde kalır.
- Duvar (wall): yazanın baktığı yönün 1,8 birim önünde, o yöne dik, 4 birim uzunluğunda, 10 sn duran engel. Oyuncular, botlar ve yerdeki (uçmayan) yaratıklar içinden geçemez; uçan yaratıklar (Arı), kanatla uçan oyuncular ve yağmur bulutu geçer. Yaratıklar duvarın çevresinden dolaşmayı bilmez, duvara takılırlar.
- Çekme (Mıknatıs, pull): arenanın merkezine düşer ve süresi boyunca (4 sn) hedefi saniyede 4 birim hızla oraya çeker. Oyuncu hızı 5 olduğu için ters yönde yürüyerek direnebilir. Botlar mıknatıstan kaçmaz.
- Yavaşlatma (slowdown): hız yarıya iner. Alan yaratıkları (Bulut) içindeki herkesi yavaşlatır; alandan çıkınca etki 0,6 sn daha sürer.
- Vur-kaç yaratıklar (ör. Kurt, predator): vurduktan sonra 2 sn geri çekilir, ömrünün son 1,5 sn'sinde sıkılıp gider. Sürü (swarm) üyelerinin ilk vuruşları 0,8 sn arayla kademelidir.
- Kovalayanlar herkesi avlar (`creaturesHuntEveryone`, varsayılan açık): yürüyen/kovalayan yaratık bir kişiyi vurup kaybolmaz; hep en yakındakine geçer, hedefi ölünce yenisini seçer ve süresi bitene kadar sahada kalır. Hedefin üstüne/yanına düşenler (Yumruk, Bomba), alan, tuzak, çekim ve mermiler bu kurala girmez, olduğu gibi çalışır.
- **Yaratık tehlikesi** (hedefli saldırı yaratıkları; global tehdit yaratıklarına uygulanmaz, değerler `GameConfig` "Yaratık tehlikesi"): kelimedeki sayılar değişmez, genel kurallar uygulanır.
  - Hız ×1,25 (`creatureSpeedMultiplier`): ortanca yaratık (4,2 → 5,25) oyuncudan (5) biraz hızlı. `slow` etiketliler oyuncu hızının 0,55–0,9 katı arasında kalır (hep oyuncudan yavaş, fark azalır). Çarpanla hız en çok oyuncunun 1,4 katına çıkar, kelimedeki hızın altına inmez.
  - Ömür ×1,4 (`creatureDurationMultiplier`).
  - **Atılma:** kovalayan yaratık hedefe 2,5 birim (gövde kenarından) yaklaşınca 0,2 sn durur, titrer ve kırmızı yanar (hazırlık, kaçma fırsatı), sonra o anki hedef noktasına doğru 0,35 sn boyunca 2,2 kat hızla düz atılır (noktayı en çok 0,6 birim geçer; yana kaçan kurtulur), ardından 2,5 sn bekler.
  - **Etiket çarpanları** (`creatureTagTunings`): `fast` atılma menzili ×1,2, atılma hızı ×1,1, yürüme hızı ×0,85, ömür ×0,75 (zaten hızlılar); `predator` menzil ×1,3, atılma hızı ×1,15; `swarm` atılmaz, hız ×0,8, ömür ×0,72 (sürü eskisi kadar); `boss` menzil ×0,5, ömür ×0,72.
  - **Sendeleme:** hasar işleyen vuruş oyuncuyu 0,6 sn yarı hıza düşürür (kalkan tutarsa sendelemez); fırlatma (knockback) ayrıca uygulanır.
  - **Vuramadığından döner:** hedef uçuyor, sığınakta, görünmez ya da yaratığın önü duvar/ev duvarıyla kapalıysa 1,5 sn sonra en yakın vurulabilir oyuncuya geçer ve bıraktığına 3 sn dönmez. Başka kimse yoksa bekler.
  - Doğma mesafesi hedeften en az 4,5 birim (`creatureSpawnMinDistance`).
  - **Botlar** atılma menzilinin %60'ını da tehlike sayar (`botPounceAwareness`), kırmızı yanan yaratığın menzilinin tamamından kaçar; kusursuz değiller (bot hızı 4).
  - **Korku ipuçları** (yalnızca görüntü/ses): yerel oyuncuya 3,5 birimden yakın zararlı yaratık varsa ekran kenarı kırmızı nabız atar (hazırlıkta tam kırmızı); ekran dışından seni kovalayan yaratık için ekran kenarında kırmızı ok; `boss` doğunca patlama, `predator`/`undead` doğunca sert vuruş sesi. Ağda atılma hazırlığı ve hedef kimliği yaratık fotoğrafıyla gider, vinyet ve ok her istemcide kendi oyuncusuna göre çizilir.
- Yanma ve kömürleşme: ateş hasarı (Ateş, Ejderha alanı, yanan kare, patlayan araç) can götürdüyse karakter 2,5 sn tutuşur (üstünde alev) ve her hasarda kömürleşmesi 0,35 artar (karakter kararır, kendiliğinden geçmez). Kalkanın engellediği vuruş tutuşturmaz. Kömürleşmiş ya da yanarken ölen karakter parçalanmaz: simsiyah ceset olarak yana yatar, birkaç saniye tüter, çevresine kül saçılır ve maç boyunca yerde kalır.
- Kan ve parçalanma (yalnızca görüntü, kurala dokunmaz): vurulana kan sıçrar, damlalar yerde kalıcı leke olur. Ateş dışı ölümde karakter 6 parçaya (2×3) ayrılıp savrulur, sekip yerde kalır. Lavda ölende kıvılcım, duman ve kömür parçaları çıkar. Çok birikirse en eskiler silinir (en çok 1500 leke, 300 parça/ceset). Yeni maç başlarken bütün kan, parça ve cesetler temizlenir.
- İtiş (Boşluk tuşu, her karakterde): bakılan yönde 1,9 birim içindekileri (65° yelpaze) güçlü savurur (yakındakini ~3,5 birim). Bekleme süresi 3 sn; boşa atılsa da süre başlar. Elenen, uçan ve yazı sırasındaki (yazarken karakter sabit) oyuncu itiş atamaz; hayalet ve uçanlar itilmez. Botlar önlerinde biri varken kendiliğinden itiş atar. İtiş hasar vermez; kuleden/sığınaktan çıkarmak için kullanılır. Görüntüde karakter itiş yönüne döner ve iki kolundan biriyle yumruk atar (sağ-sol sırayla; silah tutarken sol el).
- Karakterler birbirinin içinden geçemez: hareket eden öndekini iter, kalabalıkta itme yayılır. İtilen karakter kuleden/sığınaktan çıkarsa korumasını kaybeder, boşalan yere başkası girebilir. Hayaletler ve uçanlar (kanat) iç içe geçer (`charactersPushEachOther`).
- Can ve yaralar (`Docs/CAN_VE_YARA_PLAN.md`): can 100; denge "kaç vuruşta ölünür" diye kurulur (`Docs/HASAR_DENGESI_PLAN.md`): hafif yaratık/tehdit vuruşu 25 (4 vuruş; 75/50/25 yara eşikleriyle örtüşür), ağır 40 (3 vuruş), patlayıcı doğrudan isabet 50 (2 vuruş), hafif silah 20, ağır silah 34, uçurum 25, araç patlaması 40; zemin (lav, ateş, su, kum, kaktüs) içinde kaldıkça saniyede 10. Anında ölüm (999) yalnızca araçla ezilme ve sığınaklı büyük tehditlerde kalır. İyileşme ve boss ödülü 30, dirilme 34. Can hiçbir yerde sayı olarak yazmaz, HUD'da kalp yok. Can 75, 50 ve 25'e inince karakterin üstünde yara belirir: hafif (çizik, morluk), kötü (açık yara, yere kan damlar, sol kol sarkar, hafif topallar), parçalanmış (çizgi film tarzı kaburga/bağırsak, açık kafatası, omurga, pençe yarığı, kan izi, başında sinekler, ağır nefes, çok topallar). Kopan uzuvlar: can 25'e inince sol kol kopar, 10'a inince sağ kol da (kemik sesi `sfx_wound_sever`, büyük kan sıçraması, kol dönerek savrulup yerde kalır, omuzda güdük ve güdükten nabız gibi kan fışkırır). Kolu olmayan güdükle vurur, silah güdükte durur; yalnızca görüntüdür, kural değişmez. İyileşince kol geri gelir (sargıyla). Eşik geçince yırtılma sesi (`sfx_wound_tear`) ve kan sıçrar; iyileşince kısa süre sargı görünür. Yara yeri oyuncu kimliğine göre sabittir. Can 25 ve altında ter ve titreme; kalp atışı ve kırmızı nabız yalnızca ilk 3 sn (`lowHealthHeartbeatSeconds`), can düzelip yeniden düşerse tekrar. Kan kaybı: can 10 ve altındayken her saniye 1 can azalır (host'ta, `BleedOut`); iyileşmezse oyuncu kan kaybından ölür (ölüm nedeni "Kan kaybı"). Kalkan durdurmaz, iyileşme durdurur. Hayalet temizdir, yaratıklara yara çizilmez. Ayarlar'da "Kan ve yaralar": Tam / Çizgi film (kan yerine yıldız, kansız yara resmi, kol yine kopar ama ucu sargılı) / Kapalı (yalnızca topallama ve hafif kararma); varsayılan Tam. Steam içerik anketinde "çizgi film tarzı kan ve şiddet" işaretlenmeli. Sayılar `GameConfig` "Can ve hasar (yaralar)".
- Hayaletler: elenen oyuncu hayalet olur: yarı saydam görünür (yalnızca kendisi görür; başkalarının hayaleti ekranda görünmez), arenada gezip maçı izler; duvarlar, yaratıklar ve tehditler ona işlemez, hedef alınamaz, zarda seçilmez. Yeniden doğuş: yazan oyuncu "Yeniden canlanma" (revive) kelimesini yazarsa elenenlerden rastgele biri 34 canla hemen geri döner (tek kişilik ve ağ maçında aynı). Hayalet yoksa kelime boşa gider; kelime de bu maçta bir daha kullanılamaz. Yanarak (ateş, kömürleşme) ölenin cesedi simsiyah yere yatar ve maç boyunca kalır; diğer ölümlerde karakter kanlı parçalara ayrılır. Elenen botların hayaleti hiç görünmez ve gezmez; geriye yalnızca yerdeki parçaları ya da kömür cesedi kalır (dirilirse yeniden görünür).

## Etiket listesi (v1)
| Etiket | Anlamı |
| --- | --- |
| `slow` | Yavaş hareket |
| `fast` | Hızlı hareket |
| `flying` | Engellerin üstünden geçer |
| `swarm` | Birden fazla küçük birim |
| `undead` | Ölümsüz, kovalayıcı |
| `predator` | Hedefi kovalar, süre dolunca gider |
| `instant` | Anında etki, uyarı işaretiyle |
| `knockback` | Hedefi iter/fırlatır |
| `trap` | Yere konur, basanı etkiler |
| `slowdown` | Hedefi yavaşlatır |
| `pull` | Hedefi bir noktaya çeker |
| `armored` | Yüksek hasar, çok yavaş |
| `explosive` | Gecikmeli alan hasarı |
| `area` | Alan etkisi |
| `water` | Su; tsunami/yüzme etkileşimleri |
| `fire` | Ateş |
| `sky` | Gökten düşer, gölge uyarısı verir |
| `map_wide` | Bütün haritayı etkiler |
| `shield` | Bir hasarı engeller |
| `heal` | Can verir |
| `wall` | Engel oluşturur |
| `escape` | Geçici uçma/kaçış |
| `stealth` | Hedef alınamaz |
| `revive` | Elenenlerden biri yeniden doğar |
| `ignite` | Haritadaki tahtaları tutuşturur (yangın yayılır) |
| `weapon` | Yazana silah verir: **sol tıkla fareye doğru ateş** eder (Boşluk itiş olarak kalır; Ayarlar'da "Fareyle nişan" kapalıysa Boşluk baktığın yöne ateş eder), mermi değdiği ilk rakibe vurur (kalkan korur, duvar durdurur). Silah süreyle yok olmaz, **envantere** girer (3 yuva; şarjör `stats.magazine`, yedek `stats.reserve`, doldurma `stats.reloadSeconds`). Bkz. "Nişan ve atış" ve "Silah envanteri ve mermi". Hiçbir silah tek vuruşta elemez: hafif silahlar 20 (5 isabet), ağırlar (Tüfek, Silah, Lazer, Arbalet, Kılıç...) 34 (3 isabet); boss'a yarım hasar |
| `melee` | `weapon` ile birlikte: silah ateş etmez, sol tıkla (fareye doğru; klavye modunda Boşluk ile) önündeki yay içindekilere (menzil `stats.radius`) kelimenin hasarı kadar vurur (Kılıç: 2 hasar, menzil 1,3; Sopa). Yakın dövüş silahının mermisi yoktur, hiç bitmez. Savuruştan önce 0,2 sn hazırlık (silah parlar, vuracağı yay kırmızı noktalarla görünür, yön kilitlenir; yaydan çıkan kurtulur), vuruştan sonra 0,8 sn bekleme (`GameConfig.swordWindupSeconds`, `swordSwingCooldownSeconds`). Yakın silahlı bot en yakın rakibi kovalar |
| `vehicle` | Yazan araca biner (Motor, Araba): süresi bitene kadar hiç durmaz, WASD yön verir, arena kenarından seker, değdiğini kelimenin hasarı kadar ezer (kalkan korur; aynı kişi bir sürüşte bir kez ezilir; uçanlar ezilmez). `stats.count` araçta "kaç kişiyi ezince durur" demektir (ör. araba 1): sınır dolunca araç durur, sürücü sağ salim iner; 0 = sınırsız. `explosive` ile birlikte binaya/duvara çarpınca patlar: sürücü ölür (kalkan kurtarmaz), 2 birim içindekiler 2 ateş hasarı alıp (tutuşur) savrulur, tahtalar tutuşur. `explosive` etiketi olmayan araç eve/duvara çarpınca yalnızca durur, sürücü iner. Botlar en yakın rakibin üstüne sürer |
| `automatic` | Silahta: sol tık basılı tutulunca silahın atış hızında seri atar (Makineli, Su tabancası); diğer silahlar her tıkta bir atış |
| `arrow` | Silahta: ok menzil sonunda yere saplanır, birkaç sn görünür (Yay, Arbalet; yalnızca görüntü) |
| `boss` | Can barlı dev (Godzilla): en yakına saldırır; herkes Boşluk ile vurup (10 hasar) canını eritir, son vuran +30 can (canı tamsa kalkan) alır. Mermi de işler, yarım hasarla (`bossBulletDamageFactor` 0,5; mermi boss'ta biter). Boss canı vuruş sayısıyla yazılır (Yeti 100 = 10 vuruş, Godzilla 120, Golem 220). Kalabalıkta: kelimenin canı + (canlı oyuncu − 1) × 10, en çok 2 katı (20 kişide Yeti 200). Boss zamanla erir: saniyede canının %2'si (kimse vurmasa ~50 sn'de biter, eriyerek bitende ödül yok). Boss vuruşu 40 can (ağır vuruş). Canı en az 50 olan botlar da yakındaki (14 birim) boss'a gider: silahsızlar yanına gidip vurur, ateşli silahlılar 4 birim uzakta durup ateş eder (yakın dövüş silahlı ya da canı az bot kaçar); botlar 1,5 sn'de bir, oyuncular 0,5 sn'de bir vurur, böylece son vuruşu oyuncunun yapma şansı kalır |
| `killable` | Tek vuruşta ölen sürü üyesi (anahtar istilası): değen mermi ya da itiş onu öldürür, ödül yok |
| `shootable` | Mermiyle vurulabilen tek yaratıklı büyük tehdit (Ejderha 240, Anka kuşu 160, Ateş devi 300 can, `stats.hp`): her mermi silahın hasarı kadar can götürür (tam hasar), bitiren boss ödülü alır (+30 can, canı tamsa kalkan). Davranışı değişmez (boss gibi kovalamaz, ev yıkmaz, itişle vurulmaz). Üstünde "Ejderha 220/240" yazar |
| `sanctuary` | Sığınak yaratığı (kapibara): ortaya oturur, kımıldamaz, zarar vermez; yarıçapındaki (`stats.radius`, varsayılan 2) oyunculara hiçbir hasar işlemez |
| `reveal` | Açığa çıkaran yaratık (casus kuşlar): yaşadıkça herkesin görünmezliği/kamuflajı işlemez ve yeri ekranda işaretlenir |
| `thief` | Hırsız (simitçi martı): zarar vermez; elinde araç, silah ya da kalkan olan en yakın oyuncuya dalar, değince eşyayı (bu sırayla) kapıp 2,5 sn'de kaçar. Vurulursa (`killable`) kaptığı yere düşer, üstüne basan alır (kalan mermi/süre korunur) |
| `builder` | Kurucu (bober): zarar vermez; hedefine 3,5 birim yaklaşınca 3 sn'de bir hedefin önüne ona dik 2 birimlik kütük duvar diker. Duvar 15 sn kalır, iki itişle kırılır |
| `maze` | Labirent (backrooms, küresel): uyarı bitince arena sarı duvarlı labirente döner (düzen sunucuda rastgele, duvarlar ağda senkron); labirentin içinde çıkış kapıları (`exits`) çıkar. Süre bitince kapıda olmayan can kaybeder, duvarlar kalkar |
| `freeze_watch` | Kırmızı ışık yarışı (küresel): harita askıya alınır, herkes yatay koşu pistinin başına ışınlanır; lamba yeşil/sarı/kırmızı döner, kırmızıda kımıldayan (itilen de) hasar alıp en başa döner. Bitiş çizgisini (`finish_line`) ilk geçen silah alır, sonuncu elenir; sonra herkes eski yerine döner |
| `shuffle` | Karıştırıcı (ohio): ortada durur; ömrü boyunca 3 sn'de bir haritadaki bütün yaratıkları havuzdan rastgele başka yaratık kılığına sokar (görünüş + hız), bitince eski hâllerine döndürür. Havuz: global olmayan, kendi hızıyla koşan saldırı kelimeleri. Haritada yaratık yoksa 4 rastgele yaratık doğar. Ekran mor-yeşil titrer |

## Nişan ve atış

- **Kontroller:** karakter (silahlı da silahsız da) yürüme yönünden bağımsız fareye döner; yumruk ve Boşluk itişi de o yöne. Elinde menzilli silah varken fare imleci piksel bir nişangâha döner; karakter, kolu ve silahı fareye döner (geri geri yürüyüp ateş edebilirsin). **Sol tık ateş**, **Boşluk her zaman itiş** (silahlı biri de yakın dövüşe girebilir). Kılıç/sopa da fareye doğru savrulur. Hedef seçerken sol tık ateş etmez. Ayarlar "Fareyle nişan: kapalı" → eskisi gibi Boşluk baktığın yöne ateş eder.
- **Sapma:** her mermi nişan yönünden ± `stats.spread` derece rastgele sapar (tüfek/lazer az, kartopu/domates çok; yazmayan `weaponDefaultSpread` 3°). **Açılma (bloom):** her atış +3° (en çok 12°), ateş kesilince ~0,4 sn'de toparlanır; **koşarken ateş** +6°. Nişangâhın kolları bu açıyla açılıp kapanır.
- **Atış hızı:** `stats.fireInterval` (makineli 0,1 sn, tüfek 0,6 sn; yazmayan `weaponShotIntervalSeconds`). `automatic` etiketli silah basılı tutulunca seri atar.
- **Geri tepme:** atan, atış yönünün tersine `stats.recoil` kadar itilir (tüfek 0,45, silah 0,25; fırlatmalar neredeyse hiç); yerel oyuncuda kamera kısa itilir, nişangâh yukarı seker.
- **Mermi:** gerçek hızla düz uçar, duvarlara (Bober kütüğü, Backrooms duvarı, ev/sığınak duvarları, oyuncu duvarı) ve arena kenarına çarpıp kaybolur; menzil sonunda düşer, ok yere saplanır.
- **Vuruş hissi:** ateşli silahta (kendi `shotSound`'u olmayan) namlu alevi ve kovan; ateş sesi türe göre (`sfx_shot`, yay `sfx_shot_bow`, fırlatma `sfx_shot_throw`, lazer/değnek `sfx_shot_zap`). Vurulan atış yönünde 0,5 birim itilir ve beyaz parlar; atanın nişangâhında kısa kırmızı X ve "tık" (`sfx_hitmarker`). Hasarlar değişmedi; kutu silahı yine yalnızca iter.
- **Patlayıcı silah:** şu an `explosive` etiketli silah kelimesi yok (bazuka/el bombası eklenirse "imlecin olduğu yerde patlar" kuralı o zaman yazılacak).
- **Ağ:** istemci ateşte yalnızca birim nişan yönünü yollar (saniyede en çok 15 istek); host yönü doğrular, atış hızını, sapmayı (kendi rastgelesiyle), mermiyi, çarpışmayı ve geri tepmeyi hesaplar, atışı herkese bildirir (alev/ses). Nişan yönü diğerlerine 1 bayt açı olarak saniyede en çok 10 kez gider (karakter fareye dönsün diye). İsabeti host atanın istemcisine bildirir.
- **Botlar:** kusursuz değil: hedefi gördükten sonra 0,2-0,5 sn tepki süresi, silahın sapması + açılma + zorluğa göre nişan hatası (kolay 14°, normal 8°, zor 3°), hareketli hedefin önüne nişan almaz. Zorluk `GameConfig.botAimDifficulty` (şimdilik normal).
- Sayılar `GameConfig` "Nişan ve atış", "Nişangâh ve vuruş hissi", "Bot nişanı"; mantık `ShotSpread`, `Recoil`, `BotAim`, `ShotTracker` (testler `AimAndShotTests`).

## Silah envanteri ve mermi

- **Silahlar yok olmaz:** yazılan, yerden kapılan ya da yarışta kazanılan silah süreyle bitmez; **3 yuvalı envantere** girer. Ekranın alt ortasında 3 kutu: silahın resmi, tuşu (1-2-3), altında "şarjör/yedek" (bitmişse kırmızı), eldeki sarı çerçeveli, dolarken altında dolan çubuk.
- **Değiştirme:** 1-2-3 tuşları yuvayı ele alır, fare tekerleği sıradakine/öncekine geçer (dolu yuvalar ve bir yumruk durağı). Silah değişince doldurma ve kılıç hazırlığı iptal olur.
- **Yumruk = boş yuva:** boş yuva seçiliyken el yumruktur; göstergede o yuvada yumruk simgesi ve itiş beklemesi çubuğu çıkar. Elde kullanılabilir silah yokken (boş yuva, hiç silah yok ya da mermisi bitmiş silah) **sol tık fareye doğru yumruk atar**: kuralı itişle aynı (yelpaze, savurma, 3 sn bekleme, boss ve kütüğe vurur). Boşluk her zaman itiş olarak kalır. Fareyle nişan kapalıysa yalnızca Boşluk. Yumrukla elde olunca yeni gelen silah o yuvaya girer. Ağda istemci yalnızca yönü yollar, host itişi hesaplar ve yönü herkese bildirir.
- **Şarjör + yedek:** menzilli silahın şarjörü ve yedeği vardır (örn. tabanca 8/24, makineli 30/60, tüfek 5/15, arbalet 1/10). Şarjör bitince kendiliğinden, istenirse **R** ile yedekten doldurulur (`stats.reloadSeconds`, yazmayan `weaponDefaultReloadSeconds` 1,5 sn); dolarken ateş edilmez. Yedek de bitince silah **envanterde boş kalır**, el mermisi olan başka silaha geçer; hiç kalmazsa Boşluk yine itiş olur.
- **Yeni silah:** boş yuvaya (yumruk eldeyse o yuvaya) girip ele alınır. Aynı silah zaten varsa mermisi yedeğe eklenir. Yuvalar doluysa: yazılan silah eldekinin yerine geçer (eski silah mermisiyle yere düşer); yerdeki silah ya da kutu kapılmaz.
- **Mermi kutusu:** hayattaki birinin envanterinde menzilli silah varken haritaya 20 sn'de bir (ilki 12 sn sonra) yeşil mermi kutusu düşer, yerde en çok 3 tane (`GameConfig` "Mermi kutusu"). Üstüne yürüyen, mermi alacak silahı olan oyuncu alır: eldeki (olmazsa ilk uygun) silahın yedeğine 2 şarjörlük mermi eklenir; yedek, silahın ilk yedeğinin 2 katını (`ammoReserveCapFactor`) aşmaz. Boş silah kutuyu alınca doldurmaya başlar. Botlar yakındaki kutuya yürür (yerdeki eşya kuralı).
- **Yakın dövüş** (kılıç, sopa, tava...) mermisizdir, hiç bitmez; yalnızca savuruş hazırlığı ve beklemesi sınırlar.
- **Elenen:** envanterindeki silahlar öldüğü yere, mermileriyle birlikte düşer; kim kaparsa onun olur. Simitçi martı yalnızca eldeki silahı kapar (diğerleri envanterde kalır).
- **Kutu silahı** (silah kutusundan çıkan) aynı kalır: 5 atış, yedeksiz, mermi kutusuyla dolmaz, mermisi ya da tehdidi bitince kaybolur, yere düşmez.
- **Ağ:** envanter host'ta tutulur; istemci yalnızca "yuva seç / değiştir / doldur" isteğini bir bayt olarak yollar, host uygular. Envanter sahibine kısa bir yazı olarak (`InventoryCodec`, yalnızca değişince) gider; mermi kutuları yerdeki eşya fotoğrafıyla (`item:ammo`) gider.
- Mantık `WeaponInventory`, `WeaponSlot`, `AmmoBoxSpawner`, `LostWeaponRules`, `InventoryInput` (testler `WeaponInventoryTests`).

## Harita ve arazi
Harita 34 × 19 karelik bir ızgaradır (kare = 1 birim, 16×16 piksel). Her maçta tohumdan üretilir (`terrainSeed` 0 ise rastgele); ağ maçında host üretir, herkese durum gider.
- **Tahta köyler** (3 adet): tahta meydan ve yürüyüş yolları, içinden geçilemeyen **tahta ev duvarları** (kapılı evler), tahta zemin. Köyler patikalarla bağlanır.
- **Lav havuzu** (2) ve **uçurum yarığı** (2): içine giren (itilen ya da kendi yürüyen) düşme animasyonu oynar (~1 sn) ve **bütün canını kaybeder** (ölür); kalkan engelleyemez. Lav bitişiğindeki tahtayı ara sıra tutuşturur. Kanatla uçan ve hayaletler etkilenmez.
- **Yangın:** "Ateş" kelimesi (uyarılı alev, hasar verir) ve Ejderha tahtaları tutuşturur. Yanan tahta komşu tahtalara saniyede ~%45 olasılıkla yayılır, 5 sn yanar, sonra **kömürleşir** (tahta zemin kömür zemin olur, tahta ev duvarı çöker ve geçilebilir olur). Yanan karede duran saniyede 1 hasar alır. Çimen/patika/kömür yanmaz (üstüne düşen alev 2,5 sn kalır, yayılmaz).
- **Evler:** 5×4 karelik, 2 kare genişliğinde kapılı (kapı hep güney/ön duvarda; önü yürünebilir), sokaklar 2 kare geniş (karakterler takılmaz). Çatı kiremitle çizilir; içine girince çatı yumuşakça kaybolur, çıkınca geri gelir. Ev yanarken ya da yanıp çökünce çatı açık kalır.
- **Boss evleri yıkar:** `boss` etiketli yaratık yürürken gövdesinin değdiği ev duvarlarını yıkar (yıkılan kare temanın zemini olur, o karenin çatısı kalkar; toz, kırıntı, kamera sarsıntısı, ses). Bir evin duvarlarının %35'inden fazlası (`bossHouseCollapseRatio`) yıkılınca ev tamamen çöker: kalan duvar ve çatı gider, içindekiler açığa çıkar. Süren bir küresel tehdidin ev sığınağına (çözüm alanı eve değen "houses" tehdidi) dokunulmaz; boss o duvarlara takılır. Yıkımı host hesaplar, istemciler haritanın tam durumunu (karo + ev listesi) alır.
- **Doğma yeri:** yaratıklar evin içinde, duvarda, kaktüste ya da lav/uçurum/su/kumda doğmaz; gövdesinin (yarıçapı) sığdığı en yakın açık yere kaydırılır.
- Lav/uçuruma itilen bot oradan en yakın güvenli kareye koşar (itilmenin etkisi korunur, hasar alır).
- Botlar kendi isteğiyle lava, uçuruma, yanan karelere girmez ve alevden kaçar; ama itilirlerse girebilir. Kule/sığınak lav, uçurum ve duvar üstüne konmaz.

## Çözüm (counter) türleri
| Tür | Kullanan tehdit |
| --- | --- |
| `shelter` | Atom bombası |
| `tower` | Tsunami |
| `cave` | Ejderha |
| `shadows` | Meteor yağmuru (çözüm = gölgeleri görmek; ek olarak silah kutuları iner, bkz. aşağı) |
| `houses` | Zombi sürüsü |
| `weapons` | Anahtar istilası (çözüm = yere düşen silahlar) |
| `furniture` | Yer lav (çözüm = masa/kanepe/sandalye, kişi başı 2) |

**Anahtar istilası (`weapons`):** uyarı (5 sn) başlarken haritaya hayattaki oyuncuların yarısı kadar tabanca düşer (`counter.countRatio`, silah `counter.weapon`); herkese yetmez. Üstüne yürüyen, envanterinde yeri olan (ya da aynı silahı taşıyan), uçmayan ve araç sürmeyen oyuncu kapar. Uyarı bitince 16 anahtar kenarlardan girip en yakındakini kovalar (değen 10 can). `killable` etiketli yaratık tek mermiyle ya da itişle ölür (ödül yok). Silahlı botlar önce anahtarlara nişan alır, silahsız botlar en yakın silaha koşar. Tehdit bitince kapılmayan silahlar kaybolur. Sayılar `GameConfig` "Yere düşen silahlar"; kapma ve çarpışma host'ta.

**Silah kutusu (`counter.crates: true`, ek çözüm):** sığınağı olmayan yağmurlarda (meteor, asit, bomba, ok, yıldırım, uydu düşmesi; gölgeler yerinde kalır) ve vurulabilen tek yaratıklı tehditlerde (Ejderha, Anka kuşu, Ateş devi; mağaralar yerinde kalır) tehdit başlarken hayattaki oyuncuların üçte biri kadar (en az 1) **silah kutusu paraşütle iner** (2,5 sn; gölgesi yerde önceden görünür, inmeden açılmaz). Üstüne yürüyen, envanterinde boş yuva olan, uçmayan ve araç sürmeyen oyuncu kutuyu açar; içinden rastgele bir **menzilli** silah çıkar (havuz etiketten: `weapon` olup `melee` ve küresel olmayan kelimeler; kelimeye özel liste yok). Kutu silahı "tehdit silahıdır": vurulabilen tehdide kelimenin tam hasarını verir, **oyuncuya can götürmez, onu itişin yarısı kadar geri iter** (öldürmenin yolu gölgeye/tehdide itmek); 5 atışı vardır (`crateWeaponAmmo`), bitince ya da **tehdit bitince elden kaybolur** (martı kapıp düşürse de kutu silahı kalır). Tutanın önünde herkesin gördüğü kesikli bir **nişan çizgisi** çıkar. Kutudan çıkan silah defterde keşif sayılmaz (defter yalnızca yazılan/görülen kelimeyi sayar). Silahsız botlar kutu en yakın boş sığınaktan da yakınsa önce kutuya koşar; silahlı botlar önce vurulabilen tehdide, yoksa en yakın oyuncuya nişan alır. Alınmayan kutular tehditle kaybolur. Yazılan normal silahlar değişmez. Sayılar `GameConfig` "Silah kutusu"; yerleşim, açma, mermi ve itiş host'ta, kutular ağda yer fotoğrafıyla (tür `crates`, inişe kalan süreyle) gider.

**Yer lav (`furniture`, `fire` + `map_wide`):** 5 sn uyarıda haritaya eşya düşer (kanepe, masa, sandalye; her biri 2 kişilik çözüm alanı, sayı oyuncu sayısıyla ölçeklenir). Uyarı bitince 10 sn boyunca eşyanın üstünde olmayan, uçmayan herkes saniyede 1 ateş hasarı alır (`LavaFloorEffect`, aralık `GameConfig` "Yer lav"). Ekran `fx: "lava"` ile turuncuya döner.

**Kapibara (`sanctuary`) ve Kuşlar gerçek değil (`reveal`):** kapibara 10 sn ortada oturur; yanındakinin hasarı (kalkan harcanmadan) engellenir, botlar ona koşar. Casus kuşlar (6, uçan, `killable`, zararsız) 10 sn herkesi açığa çıkarır; hepsi vurulursa etki biter. Sayılar `GameConfig` "Sığınak yaratığı" / "Açığa çıkarma"; kurallar host'ta.

**Simitçi martı (`thief`), Bober (`builder`), Ohio (`shuffle`):** 5 martı eşyası olana dalar ve kapar; vurulan martının eşyası yere düşer ("bulan alır"), botlar yakındaki (8 birim) düşen eşyaya koşar. 3 bober 12 sn boyunca oyuncuların önüne kütük duvar diker (ağda duvar görünüşü `Style` ile gider); duvar Boşluk itişiyle iki darbede kırılır. Ohio 10 sn boyunca yaratıkları rastgele başka yaratıklara çevirir; davranış asıl kelimeden gelir, yalnızca görünüş ve hız değişir. Sayılar `GameConfig` "Hırsız" / "Kurucu" / "Karıştırıcı"; kurallar host'ta.

**Backrooms (`maze`, `exits` çözümü):** 5 sn uyarıda ışıklar titrer (ekran sarı, floresan uğultusu). Sonra harita 15 sn boyunca ~3,4 birimlik hücrelerden kazılmış bir labirente döner (her hücreye yol var, iç duvarların %12'si ayrıca açık). Labirentte 3 çıkış kapısı belirir: oyunculardan uzak, tercihen çıkmaz hücrelerde, yan yana değil; kapasite oyuncuların %60'ı kadar (20 oyuncuda kapı başı 4, herkese yetmez). Kapılar uyarıda görünmez, labirentle birlikte çıkar. Süre bitince kapıda olmayan 10 can kaybeder. Botlar labirentte ızgara aramasıyla (genişlik öncelikli) en az adımlı boş kapıya yürür. Sayılar `GameConfig` "Labirent".

**Kırmızı ışık yarışı (`freeze_watch`, `finish_line` çözümü):** Çocuk oyunu "kırmızı ışık, yeşil ışık"ın yarış hâli; dizi/markaya ait hiçbir öğe (görünüş, müzik, ad) kullanılmaz. 5 sn uyarıdan sonra harita gizlenir ve yarış boyunca işlemez (ev, lav, uçurum, su, kum, ateş yok). Arenanın ortasında soldan sağa 7 birim yüksekliğinde, kenarları duvarlı bir koşu pisti açılır; hayattaki herkes rastgele sırayla sol kenardan 5 birim içerideki başlangıç çizgisinin gerisine ışınlanır. Bitiş çizgisi sağ kenardan 3,5 birim içeride, ötesinde dev lamba-robot. Lamba yeşil (2-4 sn, robot arkası dönük, tik-tak) → sarı (0,4 sn, robot döner) → kırmızı (2-3 sn, göz tarar) döner. Kırmızı yandıktan 0,25 sn sonra (ağ gecikmesi payı) hızı 1 birim/sn'yi aşan, çizgiyi henüz geçmemiş oyuncu 10 can kaybeder ve başlangıç çizgisinin gerisine (kendi kulvarında) geri ışınlanır, en baştan başlar; bir kırmızıda en fazla bir kez; itilen de kımıldamış sayılır; kalkan engeller. Herkes çizgiyi geçince ya da 15 sn dolunca yarış biter: ilk geçen (kimse geçmediyse çizgiye en yakın) rastgele bir menzilli silah alır (normal silah, gerçek hasar verir); sonuncu (geçemeyenlerden çizgiye en uzak, herkes geçtiyse en son geçen) canı ve kalkanı ne olursa olsun elenir; tek kişi kaldıysa eleme olmaz. Sonra pist kalkar, harita geri gelir, herkes yarıştan önceki yerine döner. Botlar yeşilde çizgiye koşar, sarıda durur; her kırmızıda %15 ihtimalle 0,6 sn geç dururlar. Sayılar `GameConfig` "Kırmızı ışık". Başarım "Heykel": yarıştan hiç can kaybetmeden çık.

## Görsel
- **Tarz:** 3D piksel. Karakterler ve araçlar katmanlı piksel dilimlerinden (sprite stacking) çizilir ve gittikleri yöne döner (gözler öne bakar, yürürken hafifçe zıplar). Yaratıklar voxel modeldir ve hep kameraya bakar (yalnızca sağa-sola aynalanır), üstten bakan kamerada çarpık görünmesinler diye.
- **Sıralama:** karakterler, yaratıklar, araçlar ve ev çatıları ekrandaki yüksekliğe göre sıralanır: aşağıda duran öndekidir.
- **Derinlik:** uçurum yarığı ve lav havuzunun kenarındaki zemin aşağı inen bir yüz olarak çizilir; çukur gerçekten derin görünür.
- **Saldırı animasyonu:** yaratık her vuruşta hedefe atılır ve büyür, sonra geri çekilir; vurduğu yerde toz halkası ve saçılan toprak çıkar, kamera sarsılır (devlerde sert). Devler (boss, King Kong...) yürürken her adımda yer sarsılır ve ayaklarından toz kalkar. Yalnızca görüntüdür.
- **Işık ve atmosfer (plan `Docs/GORSEL_DERINLIK_PLAN.md` Aşama 1; yalnızca görüntü):** global 2D ışık haritaya göre renk alır (köy sıcak, kar soğuk, çöl sıcak-parlak) ve büyük tehdidin temasına geçer (atom bombası beyaz flaş → turuncu, buzul soğuk mavi, kimyasal zehir yeşili, Backrooms titreyen floresan, gece olayları karanlık). Gece bile global ışık bir alt sınırın altına inmez, oyuncuların çevresinde küçük ışık yanar; tehlike/sığınak alanları, uyarı halkaları, nişan çizgisi, vuruş izleri ve ekran tonu ışıktan etkilenmez (her zaman okunur). Işık kaynakları veridir (`Resources/Data/lights.json`): etiket → ışık (`fire` turuncu titrer, `heal` yeşil, `shield` mavi...), olaylar (patlama ve namlu alevi anlık flaş, büyü, lav karosu nabız gibi atar, yanan karo, kırmızı ışık lambası), harita ve tehdit havası (ışık rengi, renk filtresi, doygunluk, kontrast, vinyet, bloom, titreme). Aynı anda en çok N ışık yanar (kameraya yakın ve parlak olanlar). Post-processing: renk düzeltme, vinyet, Yüksek'te bloom. Ortam parçacıkları: havada toz, lav ve alev üstünde kıvılcım, karanlıkta ateş böcekleri. Karakter ve yaratıkların altında ışık yönüne uzayan yumuşak gölge. Kamera ve sarsıntı ekran pikseline oturur (sprite'lar zaten piksel ızgarasında; titreme yok).
- **Grafik kalitesi (Ayarlar):** Düşük = eski düz görünüm (ışık, post-processing, gölge, ortam parçacığı yok), Orta = sınırlı ışık (8), bloom yok, Yüksek = hepsi (24 ışık, bloom). İlk açılışta ekran kartı belleğine göre otomatik seçilir. Ayrıca "Parlama (bloom)" aç/kapa (yalnızca Yüksek'te etkili). Sayılar `GameConfig` "Işık ve atmosfer".
- **Hacim ve 3/4 görünüm (Aşama 2; yalnızca görüntü, mantık 2D kalır):** her sprite'ın ve katmanlı (voxel) modelin `_n.png` normal map eşi üreticiyle çıkar (`python Tools/GeneratePixelArt.py --normals`; katmanlı modelde kenar ve üst yüz, karoda parlaklık kabartması) ve Unity'de sprite'a kendiliğinden bağlanır. Orta ve Yüksek'te uzakta ve yüksekte duran bir "güneş" ışığı gölgelerin tersinden vurur, yaratıkların ışığa bakan yanı aydınlanır, arkası koyulaşır; gölgedeki yüz düz zeminin en az %65'i kadar aydınlık kalır (okunabilirlik). Orta ve Yüksek'te katmanlı modeller daha uzun dizilir (hafif yukarıdan 3/4 bakış; kollar ve isim etiketi buna uyar), Düşük'te eski düz görünüm. Yaratıkların yürüme döngüsü 2 yerine 6 kare (öne/arkaya eğilip yaylanma; `Tools/GenerateWalkFrames.py`), döngü süresi aynı. Sayılar `GameConfig` "Görsel derinlik Aşama 2".

## Bekleme animasyonları ve emote'lar
Yalnızca görüntü ve ses; kural, hasar ve yapay zekâ değişmez. Karakterin katmanlı gövdesi ve iki kolu kodla oynatılır (yeni sprite sheet yok). Pozlar `CharacterPoses`'ta, bekleme seçimi `IdleAnimator`'da, kurallar `EmoteRules`/`EmoteState`'te; sayılar `GameConfig` "Bekleme animasyonu", "Emote", "Bot emote'ları".

- **Bekleme (otomatik):** duran karakter hafifçe nefes alır. 3 sn hareketsiz kalınca ara ara rastgele bir sıkılma hareketi yapar (etrafına bakınır, esner, ayağıyla tempo tutar, kafasını kaşır, ıslık çalar — başında nota); 10 sn sonra oturup uyuklar ("Zzz"). Uyurken kımıldar ya da vurulursa irkilir ("!"). Canı 1 ise terler ve titrer; büyük tehdit sahadayken panikle sağa sola bakar; kazanan zafer dansı yapar; yazı sırası ondaysa kalemle karalar. Rastgelelik oyuncu kimliğinden tohumlanır: ağda ek mesaj yok, her istemci kendisi hesaplar, karakterler aynı anda sıkılmaz. Ana menüde de düğmelerin yanında bekleyen bir karakter var (tıklayınca irkilir).
- **Emote tuşları:** çark tuşu (varsayılan **T**, Ayarlar'dan değişir) basılı tutulunca farenin yerinde 8 dilimli çark açılır; fareyle dilime gidip bırakınca o emote yapılır (ortada bırakmak iptal). **4-5-6-7** ilk dört emote'un hızlı tuşları (1-2-3 envanterde). Çark açıkken sol tık ateş etmez. Yazı sırası sendeyken, düşerken ve araçtayken emote yok.
- **8 emote** (`Resources/Data/emotes.json`; yeni emote = satır, hareketi `style` alanından): Dans (3 sn, müzik), Alay ("na na na", en yakın rakibe döner, başında dil çıkaran yüz), El salla ("selam!" balonu), Gül ("HAHA"), Robot dansı, Güç gösterisi (gövde şişer, parıltı), Ağla (gözyaşı fıskiyesi, hıçkırık), Ölü taklidi (yana devrilir; tekrar basınca kalkar).
- **Kurallar:** emote sırasında yürünebilir ama yürüyünce emote biter (dans ve ölü taklidi hariç). Silah ya da yumruk kullanınca biter; yumruk yiyen emote'unu bırakır, dans eden yumruk yerse "plak cızırtısı" çıkar. İki emote arasında 1 sn bekleme. Ölü taklidi yaratıkları ve botları kandırmaz (yalnızca görüntü). Hayaletler de emote yapabilir; elenen oyuncular diğer insan hayaletlerini (ve emote'larını) görür, hayatta olanlar görmez.
- **Ortak dans:** 3 birim içinde 2+ kişi aynı anda dans ederse ritimleri eşlenir (grubun ilk başlayanının vuruşu) ve ayaklarının altında renkli disko ışıkları yanar (`DanceSync`).
- **Botlar:** biri elenince bazen alay eder, kazanınca dans eder, uzun süre güvendeyse bazen el sallar (`BotEmotes`); el sallarken/alay ederken güvendeyse durur.
- **Ağ:** istemci yalnızca 1 bayt emote numarası yollar (`EmoteRpc`); host saniyede en çok 1 isteği kabul eder, kuralları işletir ve sonucu tek bir sayıyla herkese yayar (`EmoteNetCodec`: sıra, emote, cızırtı).
- **Ses:** her emote'un kısa özgün sesi (`sfx_emote_*`), yakındakiler daha yüksek duyulur; Ayarlar'da "Emote sesleri" aç/kapa.

## Ölüm tekrarı ve ölüm bildirimi
Ölüm sinir bozucu değil komik ve öğretici olsun. Plan `Docs/OLUM_TEKRARI_PLAN.md`.
- **Ölüm nedeni (host'ta):** her hasar nedeniyle gelir (`DamageCause`: tür, kelime, kelimeyi yazan/silahı kullanan oyuncu). Yaratık yazanı, mermi atanı, kılıç saldıranı, araç sürücüyü, tehdit yazanı bilir; lav, uçurum, yanan/hasarlı zemin, kaktüs ve kırmızı ışık kendi türüyle yazılır. Öldüren hasarın nedeni `PlayerState.LastDeathCause` olur.
- **İtilerek ölüm:** biri seni itti, yumrukladı, kılıçla vurdu, mermiyle ya da yaratığıyla fırlattıysa ve **3 sn** (`pushCreditSeconds`) içinde lava, uçuruma, ateşe, hasarlı zemine, kaktüse ya da büyük tehdide düşüp öldüysen ölüm ona yazılır ("Mehmet seni nazikçe lava itti"). Lava düşme animasyonu sürerken kredi bitmez. Kendini itmek ve yaratığın/merminin doğrudan öldürmesi sayılmaz (onlar zaten kendi sahibine yazılır).
- **Ağ:** eleme bildirimi nedeni taşır (`DeathRpc`: tür + itildi biti 1 bayt, kelime kimliği, kaynak oyuncu). İstemci yalnızca gösterir.
- **Tekrar (yalnızca yerel oyuncu, her istemcide yerel):** oyun görüntüsü ekranın 1/3'ü çözünürlükte, saniyede 20 kare, son 4 sn bir halkaya kaydedilir (`ReplayRecorder`; 16 bit renk, ~40 MB). Elenince ekran 0,3 sn kararır, son 3 sn oynar, son 1 sn ağır çekim (×0,35); film şeridi, eski TV çizgileri, köşede kırmızı "TEKRAR". Sonunda ölüm karesi donar, öldürenin (oyuncu ya da en yakın aynı kelimeden yaratık) üstünde ok çıkar ve hafif yakınlaşır. Altta kart: komik cümle + kelimenin simgesi + "Yazan: Ahmet". Oyun arkada sürer; Boşluk/Esc/tık geçer; bitince hayalet olarak devam edilir. Botlarda yok.
- **Ölüm cümleleri:** dil dosyasında `death.<grup>.0..2` (grup: `creature`, `bullet`, `melee`, `vehicle`, `explosion`, `threat`, `redlight`, `lava`, `chasm`, `fire`, `ground`, `cactus`, `pushed_lava`, `pushed_chasm`, `pushed`, `self`, `unknown`); `{0}` kaynak oyuncu, `{1}` kelime. Türkçe ekler bozulmasın diye adlara ek gelmez ("Ahmet yazdı, Ejderha seni kızarttı"). Seçim `DeathLineText`.
- **Ölüm bildirimi (kill feed):** sağ üstte "Ahmet [simge] Ejderha » Ayşe"; çevre ölümlerinde yerin adı ("Lav"). 4 sn kalır, en çok 5 satır, senin öldürdüklerin sarı. Tekrar oynarken gizlenir.
- **Başarımlar:** "Kendi Kuyunu Kazdın" (kendi kelimenle elen), "Nezaket" (birini lava it), "Çok Ani" (maçın ilk turunda elen).
- **İleride:** maç sonu ünvanları ("En çok öldüren kelime", "Lav Elçisi"), tekrarı `F` ile kaydetme (GIF/PNG).
- Sayılar `GameConfig` "Ölüm tekrarı" ve "Ölüm bildirimi (kill feed)". Ayarlar'da ikisi de kapatılabilir.

## Menü ve deneme araçları
- **Ana menü:** "Host (oyunu kur)", "Katıl", "Tek kişilik oyna (botlarla)", "Defter", "Başarımlar" ve "Ayarlar". Tek kişilik oyun build'de de açılır.
- **Esc:** ölüm tekrarı oynuyorsa geçer; defter açıksa defteri kapatır, değilse ayarlar ekranını açar/kapatır (menüde de maçta da). Tek kişilik maçtan ana menüye dönüş ayarlar ekranındaki "Ana menüye dön" düğmesiyledir.
- **F1 deneme paneli:** yalnızca Unity Editor'da ve geliştirme (development) build'inde vardır; oyuncuya giden sürümde yoktur. Kelimeyi sırayı beklemeden "ben yazmış gibi" ya da "bot yazmış gibi" oynatır (kilitlemez); ölümsüzlük, zaman hızı, botları dondurma/yanına toplama, herkesi diriltme, yaratıkları ve kanı temizleme içerir.

## Ayarlar
- **Ses:** ana ses, müzik, efektler (0–%100). Kaydırıcı değişince hemen uygulanır, tık sesi yeni düzeyde duyulur.
- **Görüntü:** tam ekran, çözünürlük (ekranın desteklediği boyutlar arasında önceki/sonraki), dikey eşitleme (VSync). "Uygula" ile değişir.
- **İsim etiketleri:** karakterlerin üstündeki adları gizler/gösterir (yalnızca bu bilgisayarda).
- **Fareyle nişan:** açık (varsayılan) → silahla sol tık ateş, Boşluk itiş; kapalı → yalnızca klavye, Boşluk baktığın yöne ateş eder.
- **Emote sesleri:** dans müziği, "na na na", gülme gibi emote seslerini açar/kapar. **Emote çarkı tuşu:** T, G, B, V, Z, X, C ya da Q (tıklayınca sıradaki).
- **Ölüm tekrarı:** elenince ağır çekim tekrar ve ölüm kartı (kapalıyken ekran kaydı da yapılmaz). **Ölüm bildirimleri:** sağ üstteki kill feed.
- **Dil:** Türkçe ↔ English düğmesi; değişince yazılar hemen değişir ve kaydedilir (bkz. "Dil").
- Ayarlar açıkken oyun durmaz (çok oyunculu); yalnızca yazma, hareket, itiş ve hedef seçme girdisi oyuna gitmez.
- Kayıt kişisel ve yerel: `persistentDataPath/settings.json`; bozuk ya da yoksa varsayılanlarla başlanır.

## Dil
- **Diller:** Türkçe (`tr`) ve İngilizce (`en`). Dil kişiseldir (ayar), sunucuya gitmez; aynı maçta herkes kendi dilinde görür.
- **İlk açılış:** kayıt yoksa sistem dili Türkçe ise Türkçe, değilse İngilizce.
- **Arayüz metinleri** kodda değil `Assets/Resources/Data/lang_tr.json` ve `lang_en.json`'dadır (anahtar → metin). Yeni metin = iki dosyaya birer satır; testler iki dosyada aynı anahtarları, boş metin olmamasını ve `{0}` yer tutucularının iki dilde aynı olmasını denetler. Eksik metin önce Türkçe'ye, o da yoksa anahtarın kendisine düşer (editörde bir kez uyarır).
- **Kelimeler:** `words.json`'da her kelimenin `displayEn` ve `descriptionEn` alanı var; defter, maç akışı ("X wrote: Zombie"), maç sonu listesi, yaratık yazıları ve tehdit alarmı seçili dilde gösterilir. Etiket adları `tag_names.json`'da `name` (Türkçe) ve `nameEn`.
- **Yazarken dil serbest:** oyuncu hangi dilde oynarsa oynasın kelimeyi Türkçe ya da İngilizce yazabilir (İngilizce ad da eşleşme anahtarıdır). Kilit kelime kimliği üzerinden olduğu için "zombi" yazıldıysa "zombie" de reddedilir. Bir kelimenin İngilizce adı başka kelimenin adı/eş anlamlısıyla çakışamaz (test korur).
- **Ağ:** host yalnızca kimlik ve sayı gönderir (kelime id, durum kodu, alan türü ve doluluk); yazıları her istemci kendi dilinde üretir. Yaratık yazısında kelime adının yerine `{w}` belirteci gider. İstisna: kadroda adı boş oyuncuya host'un verdiği varsayılan ad ("Oyuncu 3" / "Player 3") host'un dilindedir.

## Ses
- Bütün sesler kodla üretilen retro (chiptune) WAV'lardır: `Tools/GenerateSounds.py` (yalnızca Python standart kütüphanesi, sabit seed: her çalıştırmada aynı dosyalar). Çıktı `Assets/Resources/Audio/`. Beğenilmeyen ses aynı adlı WAV ile değiştirilebilir.
- **Kelime sesi etiketlerden gelir** (`Assets/Resources/Data/sfx_tags.json`): kurallar sırayla denenir, kelimenin taşıdığı ilk eşleşen etiketin sesi çalar (explosive → patlama, fire/ignite → ateş, water → su, shield → kalkan, heal/revive → iyileşme, flying/sky/escape → kanat, boss → patlama, predator/undead → sert vuruş). Büyük tehdit (`scope: "global"`) → siren. Eşleşme yoksa yaratık doğma sesi. Yeni eşleme = JSON'a satır.
- Diğer sesler: zar dönmesi ve durması, yazı tuşu, kelime kabul/ret, tur yanması, vuruş (başkasının vuruşu daha kısık), eleme, araç patlaması, zafer/yenilgi, arayüz tıkı, defter sayfası.
- **Müzik:** menüde ve maç dışında sakin döngü, maçta tempolu döngü, büyük tehdit sahadayken gerilim döngüsü; aralarında çapraz geçiş.
- Aynı ses kısa sürede üst üste çalmaz, aynı anda en çok `audioMaxSimultaneousSfx` efekt çalar, perde her çalışta hafifçe değişir. Değerler `GameConfig` (`audio*`).

## Koleksiyon defteri
Oyuncunun maçlarda karşılaştığı kelimeleri topladığı kişisel defter. Yalnızca ilerleme ve merak hedefidir: **oyun dengesini etkilemez**, kelimelere güç vermez, zar kurallarını değiştirmez.

**Durumlar** (her kelime için bir tane, üstteki alttakini ezer):
1. **Keşfedildi:** kelimeyi sen yazdın ve sunucu kabul etti.
2. **Görüldü:** kelimeyi maçta başkası (oyuncu ya da bot) yazdı ve kabul edildi.
3. **Bulunmamış:** hiç karşılaşmadın.

- Görülmüş bir kelimeyi sonradan yazarsan keşfedildi olur; keşfedildi hiçbir zaman görüldüye düşmez.
- Eş anlamlılar ana kelimeye sayılır: eş anlamlıyı yazmak ana kelimenin kaydını açar ve sayacını artırır; eş anlamlı defterde ayrı satır olmaz.
- Reddedilen kelimeler (bilinmeyen, maçta kullanılmış) ve öneriler deftere işlenmez.

**Sayaçlar** (her kelime için):
- **Yazdın:** kabul edilen yazma sayısı.
- **Gördün:** başkasının yazdığı, kabul edilen sayısı. Kendi yazdığın gördüne eklenmez.

**Defterde görünüm:**
| Durum | Resim | Ad | Açıklama | Etiketler | Sayaçlar |
| --- | --- | --- | --- | --- | --- |
| Bulunmamış | yok, "???" | "???" | ipucu: kategori + ilk harf + harf sayısı (ör. "Yaratık · Z · 5 harf") | yok | yok |
| Görüldü | soluk | soluk | kilitli | yok | Gördün |
| Keşfedildi | tam | tam | açık | Türkçe etiket adları (ör. "Hızlı", "Uçan") | Yazdın + Gördün |

- Harf sayısına boşluk dahil değildir.

**Sekmeler:** Tümü / Yaratıklar (`category: "attack"`, `scope` global değil) / Savunma (`category: "defense"`) / Büyük tehditler (`scope: "global"`).
- Her sekmenin üstünde "X / N keşfedildi" yazar (X = o sekmede keşfedilen, N = o sekmedeki toplam ana kelime). Görüldüler X'e sayılmaz.
- N `words.json`'dan hesaplanır; yeni kelime eklenince otomatik büyür.

**Maç sonu:** yeni kayıt varsa sonuç ekranında "Deftere X yeni kelime eklendi!" çıkar (X = bu maçta bulunmamıştan görüldüye ya da keşfedildiye geçen kelime sayısı). Hiç yoksa satır gösterilmez.

**Kayıt:** kişisel ve yerel; oyuncunun bilgisayarında bir dosyada tutulur (ileride Steam Cloud ile eşitlenir). Sunucuya ya da diğer oyunculara gönderilmez. Kayıt dosyası maç sonunda ve oyundan çıkarken yazılır.

**İleride (şimdi yapılmayacak):**
- [ ] Bir sekmeyi %100 keşfedene küçük kozmetik ödül (ör. karakter şapkası, isim rengi). Oyun dengesini etkilemez.
- [ ] Steam başarımları: "10 / 50 / 100 kelime keşfet", "Tüm büyük tehditleri keşfet".
- [ ] Steam Cloud ile defter eşitleme.
- [ ] Defterde "en çok yazdığın 5 kelime" istatistiği.

## Başarımlar
Oyun içinde tutulur (Steam'e şimdilik bağlı değil; `IAchievementSink` ile sonradan bağlanır). Tanımlar `Resources/Data/achievements.json`, kayıt `persistentDataPath/achievements.json`.

**Türler** (`kind`): `words_written` (yazdığın kelime; isteğe bağlı `tags` hepsi olmalı, `maxSeconds` yazma süresi sınırı), `matches_played` (`minPlayers`), `wins` (`maxHealth` maç sonu can sınırı, `flawless` hiç can kaybetmeden), `threats_survived` (`perMatch` tek maçtaki en yüksek, `tags` tehdidin kelimesinde olmalı, `unharmed` tehdit sürerken hiç can kaybedilmemeli), `revived`, `collection_discovered` (defterdeki keşif sayısı), `emotes_used` (yaptığın emote; `tags` emote kimlikleri, `perMatch` tek maçtaki sayı), `group_dance` (ortak dansa katılma), `play_dead_fooled` (ölü taklidi yaparken zararlı bir yaratık 1,6 birim yaklaşıp can almadan 3,5 birim uzaklaşırsa), `self_elimination` (kendi kelimenle elenme), `pushed_into_lava` (ittiğin biri 3 sn içinde lavda ölür), `first_turn_elimination` (ilk turda elenme). `target` gereken sayı, `hidden` açılana kadar "???".

**Sayma kuralları:** yalnızca bu bilgisayardaki oyuncunun yaptıkları sayılır. Yazma süresi zar animasyonundan sonra, yazma aşaması başlayınca başlar. Küresel tehditten sağ çıkmak: tehdidin uyarısı + süresi + 1 sn pay bittiğinde hayatta olmak (arada elenen, sonra canlansa da sayılmaz; maç tehdit sürerken biterse hayatta olan sayılır). Can kaybı iyileşmeyle silinmez.

**Emote başarımları:** "Dans Pisti" (ortak dansa katıl), "Ölü Taklidi" (ölü taklidi yaparken yaratık yanından geçip vurmadan gitsin), "Kibar" (bir maçta 10 kez el salla).

**Meme paketi başarımları:** "Lav Ustası" (yer lavdan hiç yanmadan sağ çık: `fire` + `map_wide`, `unharmed`), "Ohio'dan Selamlar" (Ohio yaz: `shuffle`), "Çıkışı Buldum" (Backrooms'tan hiç can kaybetmeden çık: `maze`, `unharmed`).

## Ağ mimarisi (Aşama 3 kararı)
- **Kütüphane:** Netcode for GameObjects (Unity'nin resmi çözümü). Bağlantı katmanı (transport) önce Unity Transport ile yerel ağda denenir; Steam lobisi/daveti en sona kalır (Steamworks entegrasyonu, test için App ID 480).
- **Model:** Host yetkilidir (sunucu + oyuncu aynı kopyada). Zar, tur sırası, kelime doğrulaması, yaratık/tehdit sonuçları ve eleme sadece host'ta hesaplanır; istemci yalnızca girdi (hareket, yazılan kelime, hedef tıklaması) gönderir ve olayları alıp gösterir.
- **Kod kuralı:** Oyun mantığı (TurnManager, Dice, CreatureModel, ThreatDirector...) ağdan bağımsız düz C# olarak kalır; ağ katmanı onu sarar, mantığa ağ kodu karışmaz.
- **Kopan oyuncu:** Bot devralır (BotController).
- **Sıra:** 1) paket + yerel host/istemci bağlantısı, 2) TurnManager host'ta, olaylar istemcilere, 3) hareket senkronu, 4) yaratık/tehdit senkronu, 5) Steam lobisi, 6) kopan oyuncu → bot.

## Açık sorular
- Oyunun adı
- ~~Grafik tarzı~~ — karar verildi: 3D piksel (bkz. "Görsel")
- Hayaletler tam olarak ne yapacak?
- Yazan kişi kendi tehdidinden etkilenecek mi?
