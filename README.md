# Flappy Bird (Windows Forms)

Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevi.
Windows Forms üzerinde `Timer` ile çalışan bir oyun döngüsü, klavye/fare olayları, çarpışma kontrolü ve
nesne tabanlı bir sınıf yapısıyla geliştirilmiş Flappy Bird benzeri bir masaüstü oyunu.

## Kullanılan Teknolojiler
- C# / .NET 10
- Windows Forms (`Timer`, `KeyDown` / `KeyUp`, `Paint`, `ToolStrip`)
- GDI+ (`System.Drawing`) ile çizim
- Harici NuGet paketi kullanılmamıştır.

## Özellikler
- Kuş **Space** veya **fare tıkı** ile zıplar, yer çekimiyle düşer
- 3 engel sağdan sola hareket eder; ekrandan çıkan engel rastgele boşlukla yeniden konumlandırılır
- Engele veya zemine çarpınca oyun durur ve **Game Over** ekranı gösterilir
- Her geçilen engelde skor +1
- **Yeni Oyun** butonu, **R** veya **F2** ile yeniden başlatma
- En yüksek skor `highscore.txt` dosyasında saklanır *(isteğe bağlı geliştirme)*
- Her 5 puanda seviye atlanır ve oyun hızlanır *(isteğe bağlı geliştirme)*
- Çift tamponlu (double-buffered) çizim sayesinde titremesiz görüntü

## Kontroller
| Tuş | İşlev |
|---|---|
| Space / Sol tık | Zıpla (ilk basış oyunu başlatır) |
| R / F2 | Yeni oyun |

## Sınıf Yapısı
| Sınıf | Görevi |
|---|---|
| `GameObject` | Tüm oyun nesnelerinin soyut (abstract) atası: konum, boyut, `Update()`, `Draw()`, `Intersects()` |
| `Bird` | Oyuncu; yer çekimi, zıplama, hıza göre dönme |
| `PipePair` | Üst + alt borudan oluşan engel; kendi çarpışma kontrolünü override eder |
| `GameState` | Oyun durumu: `Ready`, `Playing`, `GameOver` |
| `FlappyGame` | Oyun kuralları: skor, hız, seviye, engel döngüsü, çarpışma |
| `HighScoreStore` | Rekoru dosyaya yazma / dosyadan okuma |
| `GameRenderer` | Oyunu ekrana çizme (gökyüzü, borular, zemin, yazılar) |
| `GameCanvas` | Çift tamponlu çizim paneli |
| `Form1` | Pencere, Timer ve kullanıcı girişleri |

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
- Hareket kare bazlıdır (her `Timer` adımında sabit miktar); bilgisayar yavaşlarsa oyun da yavaşlar.
- Ses efekti yoktur.
- Rekor dosyası uygulamanın çalıştığı klasöre (`bin/...`) yazılır.

## Geliştiren
- Ad Soyad: Muhammet Yasir Çelik
- Öğrenci No: 250542010
