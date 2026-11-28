# Flappy Bird (Windows Forms)

Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevi.
Windows Forms üzerinde `Timer` ile çalışan bir oyun döngüsü, klavye/fare olayları, çarpışma kontrolü ve
nesne tabanlı bir sınıf yapısıyla geliştirilmiş Flappy Bird benzeri bir masaüstü oyunu.
Tüm grafikler ve sesler kodla üretilir: paralaks manzara, gece-gündüz döngüsü, parçacık efektleri, madalyalar ve zorluk seviyeleri.

## Kullanılan Teknolojiler
- C# / .NET 10
- Windows Forms (`Timer`, `KeyDown` / `KeyUp`, `Paint`, `ToolStrip`)
- GDI+ (`System.Drawing`, `System.Drawing.Drawing2D`) ile tüm grafikler kodla çizilir (resim dosyası yok)
- `System.Media.SoundPlayer` ile ses; sesler de kodla üretilir (ses dosyası yok)
- Harici NuGet paketi kullanılmamıştır.

## Özellikler
**Oynanış**
- Kuş **Space**, **W**, **↑** veya **fare tıkı** ile zıplar, yer çekimiyle düşer; hızına göre burnu yukarı/aşağı döner
- 3 engel sağdan sola hareket eder; ekrandan çıkan engel rastgele ama **adil** bir boşlukla yeniden yerleşir
  (art arda iki boşluk arasındaki yükseklik farkı sınırlıdır, imkânsız geçiş olmaz)
- **Daire–dikdörtgen çarpışma kontrolü**: kuşun yuvarlak şekline uygun, kutu kontrolünden daha adil
- Boruya çarpan kuş sekip yere düşer, sonra **Oyun Bitti** paneli gelir
- **3 zorluk seviyesi** (Kolay / Normal / Zor): boşluk genişliği, hız ve engel aralığı değişir *(isteğe bağlı)*
- Her 5 puanda **seviye atlanır** ve oyun hızlanır; ekranda "SEVİYE X" yazısı çıkar *(isteğe bağlı)*
- İleri seviyelerde **hareketli borular**: boşluk yukarı-aşağı salınır (Zor'da 5, Normal'de 10, Kolay'da 20 puandan sonra)
- **Madalyalar**: 10 puan bronz, 20 gümüş, 30 altın, 40 platin
- Her zorluk için ayrı **rekor**, `highscore.txt` dosyasında saklanır *(isteğe bağlı)*
- **Duraklatma** (P / Esc); pencere arka plana geçince oyun kendiliğinden duraklar
- **Delta time**: hareketler piksel/saniye cinsinden hesaplanır, oyun her bilgisayarda aynı hızda akar

**Grafik ve ses**
- **Paralaks manzara**: bulutlar, uzak tepeler, şehir silüeti ve çalılar farklı hızlarda kayar (derinlik hissi)
- **Gündüz → gün batımı → gece → şafak** döngüsü: her 10 puanda renkler yumuşakça değişir; gece yıldızlar ve ay çıkar, pencereler yanar
- **Parçacık efektleri**: zıplarken hava bulutu, skor alınca parıltı, çarpınca saçılan tüyler, yere düşünce toz
- Çarpışmada **ekran sarsıntısı** ve **beyaz parlama**
- Kanat çırpan, gradyan renkli, gözlü ve gagalı kuş; silindir görünümlü borular
- Konturlu büyük yazılar, skor alınınca büyüyüp küçülen sayı
- Animasyonlu **Oyun Bitti paneli**: madalya, sayarak artan skor, "YENİ!" rekor rozeti
- **Ses efektleri**: zıplama, skor, seviye atlama, çarpma, düşme (M ile açılıp kapanır)
- Çift tamponlu (double-buffered) çizim sayesinde titremesiz görüntü; zamanlayıcı çözünürlüğü artırılarak ~100 kare/saniye

## Kontroller
| Tuş | İşlev |
|---|---|
| Space / W / ↑ / Sol tık | Zıpla (ilk basış oyunu başlatır; oyun bitince tekrar oynatır) |
| P / Esc | Duraklat / devam et |
| R / F2 | Yeni oyun |
| 1 / 2 / 3 | Zorluk: Kolay / Normal / Zor (hazır ekranında veya oyun bitince) |
| M | Sesi aç / kapat |

## Sınıf Yapısı
| Sınıf | Görevi |
|---|---|
| `GameObject` | Tüm oyun nesnelerinin soyut (abstract) atası: konum, boyut, `Update(dt)`, `Draw()`, `Intersects()` |
| `Bird` | Oyuncu; yer çekimi, zıplama, kanat ve dönüş animasyonu, daire çarpışma alanı |
| `PipePair` | Üst + alt borudan oluşan engel; hareketli boşluk, daire–dikdörtgen çarpışma, `Intersects` override |
| `Particle`, `ParticleSystem` | Parçacık efektleri (tüy, toz, parıltı); `Particle` da `GameObject`'ten türer |
| `Scenery` | Paralaks manzara katmanları ve gece-gündüz renk geçişleri |
| `GameState`, `GameSound`, `Medal` | Oyun durumu (`Ready`, `Playing`, `Dying`, `GameOver`), ses türleri, madalyalar |
| `Difficulty`, `DifficultySettings` | Zorluk seviyeleri ve her birinin ayarları (`record`) |
| `FlappyGame` | Oyun kuralları: skor, seviye, hız, engel döngüsü, çarpışma, rekor; ses için olay (event) yayınlar |
| `HighScoreStore` | Her zorluğun rekorunu dosyaya yazma / dosyadan okuma |
| `SoundEffects` | Sesleri kodla üretir (WAV) ve çalar; ses aygıtı yoksa sessiz çalışır |
| `GameRenderer` | Oyunu ve tüm ekranları çizer (hazır, skor, duraklatma, oyun sonu, madalya) |
| `GameCanvas` | Çift tamponlu çizim paneli |
| `TimerResolution` | Windows zamanlayıcı çözünürlüğünü 1 ms'ye indirir (daha akıcı oyun) |
| `Form1` | Pencere, oyun döngüsü (Timer + Stopwatch ile delta time) ve kullanıcı girişleri |

### Oyun döngüsü nasıl çalışır?
1. `Timer` yaklaşık her 10 ms'de bir tetiklenir.
2. `Stopwatch` ile son kareden bu yana **gerçekte geçen süre** (`dt`) ölçülür.
3. Bu süre küçük eşit adımlara bölünüp `FlappyGame.Update(dt)` çağrılır: konum = hız × dt.
4. `Invalidate()` ile panel yeniden çizdirilir; `Paint` olayında `GameRenderer` her şeyi çizer.

## Kurulum ve Çalıştırma
1. Depoyu klonlayın:
   ```
   git clone https://github.com/YasirCelikStack/YMH219-FlappyBird.git
   ```
2. `YMH219-FlappyBird.slnx` dosyasını Visual Studio 2026 ile açın (.NET 10 SDK gerekir).
3. `F5` ile çalıştırın.

## Ekran Görüntüleri
![Oyun sırasında](screenshots/oyun.png)
![Game Over](screenshots/gameover.png)

## Bilinen Sınırlamalar / Geliştirme Notları
- `SoundPlayer` aynı anda tek ses çalar; yeni ses öncekini keser (kısa efektler için sorun olmaz).
- Rekor dosyası uygulamanın çalıştığı klasöre (`bin/...`) yazılır.
- Grafikler GDI+ ile işlemcide çizilir; çok eski bilgisayarlarda kare hızı düşebilir (oyun hızı yine aynı kalır).

## Geliştiren
- Ad Soyad: Muhammet Yasir Çelik
- Öğrenci No: 250542010
