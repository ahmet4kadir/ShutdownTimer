<p align="center"><img src="Assets/app.png" width="96" alt=""></p>
<h1 align="center">Shutdown Timer · Kapatma Zamanlayıcı</h1>
<p align="center"><a href="#türkçe">Türkçe</a> · <a href="#english">English</a> · <a href="https://github.com/ahmet4kadir/ShutdownTimer/releases/tag/executable">İndir / Download</a></p>

## Türkçe

Windows bilgisayarını belirli bir süre sonra ya da belirli bir saatte kapatan küçük bir uygulama.

| Süre sonunda | Belirli saatte | Geri sayım |
| --- | --- | --- |
| ![Süre sonunda kapatma ekranı](docs/screenshots/tr-duration.png) | ![Belirli saatte kapatma ekranı](docs/screenshots/tr-clock.png) | ![Geri sayım ekranı](docs/screenshots/tr-active.png) |

### Özellikler

- Hazır süreler (15 dk, 30 dk, 1 sa, 2 sa) veya elle saat, dakika, saniye
- Belirli bir saatte kapatma; saat geçmişse ertesi gün
- Canlı geri sayım, kapanış saati ve tek tıkla iptal
- Koyu ve açık tema; istersen Windows temasını izler
- Türkçe, İngilizce, Almanca, İspanyolca, Fransızca, Portekizce, Rusça

### Kullanım

1. [Sürüm sayfasından](https://github.com/ahmet4kadir/ShutdownTimer/releases/tag/executable) `ShutdownTimer.exe` dosyasını indirip çalıştır. Windows 10/11 64 bit gerekir, kurulum gerekmez.
2. Süreyi veya saati seç, **Kapatmayı kur** düğmesine bas.
3. Vazgeçersen **Kapatmayı iptal et** düğmesine bas.

Kapatmayı Windows'un kendisi yapar: pencereyi kapatsan da kapatma kurulu kalır. Süre dolunca açık programlar zorla kapatılır, bu yüzden çalışmanı kaydet.

Dosya imzalı olmadığı için SmartScreen ilk açılışta uyarabilir. Ayarlar `%AppData%\ShutdownTimer\settings.json` dosyasında durur.

## English

A small app that shuts down your Windows computer after a while or at a set time.

| After a duration | At a set time | Countdown |
| --- | --- | --- |
| ![Screen for shutting down after a duration](docs/screenshots/en-duration.png) | ![Screen for shutting down at a set time](docs/screenshots/en-clock.png) | ![Countdown screen](docs/screenshots/en-active.png) |

### Features

- Quick times (15 min, 30 min, 1 h, 2 h) or your own hours, minutes and seconds
- Shut down at a set time; if it has passed, the next day
- Live countdown, shutdown time and one-click cancel
- Dark and light theme, or follow Windows
- Turkish, English, German, Spanish, French, Portuguese, Russian

### Usage

1. Download `ShutdownTimer.exe` from the [release page](https://github.com/ahmet4kadir/ShutdownTimer/releases/tag/executable) and run it. It needs 64-bit Windows 10/11 and no installation.
2. Choose a duration or a time and press **Schedule shutdown**.
3. Changed your mind? Press **Cancel shutdown**.

Windows itself does the shutdown, so it stays scheduled even if you close the window. Open programs are forced to close when time runs out, so save your work.

The file is not signed, so SmartScreen may warn you the first time. Settings are kept in `%AppData%\ShutdownTimer\settings.json`.

### Development

Needs the .NET 8 SDK on Windows.

```
dotnet run --project ShutdownTimer.csproj
dotnet test tests/ShutdownTimer.Tests
dotnet publish ShutdownTimer.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

- To add a language, copy `Languages/en.json`, translate it and add its code to `Localizer.Languages`. The tests check that no text is missing or cut off.
- The tests use a stand-in for Windows and never schedule a real shutdown.
- A push whose commit message contains `[screenshots]` refreshes the pictures; on `main`, `[release]` replaces the exe of the release.
