<p align="center">
  <img src="src/Glance.App/Assets/logo-128.png" width="96" alt="Glance logosu">
</p>

<h1 align="center">Glance</h1>

<p align="center">
  <b>Bir kez kur, her şeyi aç — anında.</b><br>
  Windows 10 ve 11 için hızlı, ücretsiz ve açık kaynak görüntü görüntüleyici.
</p>

<p align="center">
  <a href="../../releases/latest"><b>⬇ Son sürümü indir</b></a>
  &nbsp;·&nbsp;
  <a href="README.md">English</a>
</p>

![Ortam ışığı ve film şeridiyle bir fotoğrafı gösteren Glance](site/screenshot.jpg)

## Neden Glance?

- **Windows'un açamadıklarını açar.** iPhone'unuzdaki HEIC, AVIF, WebP, JPEG XL, fotoğraf makinesi RAW dosyaları, Photoshop dosyaları, HDR/EXR — Microsoft Store codec eklentisi gerekmez, başka hiçbir şey kurmanız gerekmez.
- **Hızlıdır.** Görüntüler arka planda ekran boyutunda çözülür, GPU'da çizilir ve gezindiğiniz yöndeki sonraki 16 fotoğraf önceden hazırlanır. Film şeridindeki küçük nokta hangilerinin anında açılacağını gösterir.
- **Explorer küçük resimleri:** Windows'un normalde boş ikon olarak gösterdiği formatlar için de.
- **Gizlidir.** Telemetri yok, hesap yok, internet bağlantısı yok. Fotoğraflarınız bilgisayarınızdan çıkmaz.
- **Ücretsiz ve açık kaynak**, GPL-3.0 lisanslı.

## Özellikler

| | |
|---|---|
| **Görüntüleme** | İmleç etrafında yakınlaştırma, momentumlu kaydırma, sığdır / %100 geçişi, döndürme, yatay/dikey çevirme (**H** / **V**), saydamlık dama tahtası, tam ekran, dokunmatik ve touchpad hareketleri |
| **Gezinme** | Ada, tarihe veya boyuta göre sıralanabilir klasör gezinme, geçerli fotoğrafı ortada tutan kart film şeridi, parmakla veya iki parmakla touchpad'de kaydırarak gezinme, sürükle-bırak, panodan yapıştırma (**Ctrl+V**), son açılanlar, çok sayfalı PDF ve TIFF gezinme, tek pencere |
| **Görünüm** | Mica / Acrylic arka plan, fotoğrafın renklerini yayan ortam ışığı, yay (spring) hissiyle geçişler (kayma, yumuşak geçiş, yakınlaştırma, paralaks — Ayarlar'dan seçilir; Windows'ta animasyonlar kapalıysa buna uyulur), tam görüntüye büyüyen film şeridi kartları, sistem / açık / koyu tema, duyarlı araç çubuğu |
| **Zen modu** | Pencere çerçevesi, başlık çubuğu ve düğmeler yok, yalnızca fotoğraf. Kontroller sadece alt kenarda belirir (**Z**) |
| **Galeri** | Klasörün tamamı, mevcut fotoğraftan dalga gibi açılan bir küçük resim ızgarasında; + / − veya Ctrl+tekerlek ile boyutlandırılır, açılan resim tam görünüme büyür (**G**) |
| **Slayt gösterisi** | Ayarlanabilir süre ve isteğe bağlı Ken Burns hareketiyle tam ekran (**S**) |
| **Bilgi paneli** | Canlı RGB histogram, fotoğraf makinesi, lens, pozlama (diyafram · enstantane · ISO · odak uzaklığı), çekim tarihi, GPS konumu (**I**) |
| **Düzenleme** | Kayıpsız JPEG döndürme, tutamaçlı ve en-boy oranlı kırpma (**C**), yeniden adlandırma (**F2**), kalite ve boyut ayarıyla JPEG / PNG / WebP / AVIF / JPEG XL / TIFF / BMP olarak farklı kaydet (**Ctrl+S**). Orijinal dosya habersizce değiştirilmez: yerinde kaydetmede orijinal önce Geri Dönüşüm Kutusu'na taşınır |
| **Karşılaştırma** | İki fotoğraf yan yana, yakınlaştırma ve kaydırma senkronize (**K**) |
| **Büyüteç** | 8 kat büyüteç ve renk seçici; tıklayınca `#RRGGBB` kopyalanır (**L**) |
| **Renk teması** | Bilgi panelinde fotoğrafın baskın renkleri ve renk çemberi uyumu (tamamlayıcı, üçlü, …); temanın tamamı CSS değişkenleri, Tailwind v4 `@theme` bloğu, SCSS değişkenleri, JSON ya da düz hex listesi olarak kopyalanır veya kaydedilir |
| **Animasyon** | GIF ve animasyonlu WebP; oynat / duraklat ve kare kare ilerleme |
| **Renk** | Gömülü ICC profilleri sRGB'ye dönüştürülür (iPhone'un Display P3 fotoğrafları doğru görünür), HDR ton eşlenir |
| **Güvenlik ağı** | Silme Geri Dönüşüm Kutusu'na gider, 5 saniye içinde geri alınabilir |
| **Ayarlar** | Tema, fare tekerleği modu (yakınlaştır / gez), ortam ışığı, film şeridi, dama tahtası, slayt gösterisi, sıralama ve Windows varsayılan uygulama kaydı (**Ctrl+,**) |
| **Diller** | Türkçe ve İngilizce |

## Desteklenen formatlar

| Tür | Formatlar |
|---|---|
| Günlük | JPEG, PNG / APNG, GIF, BMP, TIFF (çok sayfalı), ICO |
| Modern | **HEIC / HEIF**, **AVIF**, **WebP**, **JPEG XL**, JPEG XR, JPEG 2000, QOI |
| Fotoğraf makinesi RAW | CR2, CR3, NEF, NRW, ARW, DNG, RAF, ORF, RW2, PEF, SRW, 3FR, IIQ, X3F ve fazlası — makinenin önizlemesi anında görünür, yakınlaştırınca tam RAW işlenir |
| Profesyonel | PSD / PSB, TGA, EXR, Radiance HDR, SVG, DDS, PCX, PNM |
| Eski ve özel | XPM / XBM, SGI, Sun raster, WBMP, MNG / JNG, DPX, Cineon, FITS, CUR (imleçler), JPX / JPM |
| Belgeler | PDF (çok sayfalı), PDF uyumlu kaydedilmiş Illustrator `.ai`, gömülü önizlemesi olan EPS — Windows'un kendi PDF motoruyla, Ghostscript olmadan |

Glance HEIC dosyası *yazmaz* (patentli bir format); yalnızca okur.

## Klavye kısayolları

Uygulamada **?** tuşuna basarak hepsini görebilirsiniz.

| Tuşlar | İşlem |
|---|---|
| ← → · PgUp PgDn | Önceki / sonraki görüntü |
| Home · End | Klasördeki ilk / son görüntü |
| [ ] · Alt+←/→ | Önceki / sonraki sayfa (PDF, TIFF) |
| Fare tekerleği · + − | Yakınlaştır / uzaklaştır (veya Ayarlar'dan gezinme) |
| 0 · 1 · çift tık | Pencereye sığdır · gerçek boyut · ikisi arasında geçiş |
| R · Shift+R · H · V | Sağa / sola döndür · yatay / dikey çevir |
| F · F11 · Esc | Tam ekran / çıkış |
| Z | Zen modu |
| G | Galeri |
| S | Slayt gösterisi |
| B | Ortam ışığını aç / kapat |
| I | Bilgi paneli |
| C · F2 · Ctrl+S | Kırp · Yeniden adlandır · Farklı kaydet |
| K · L | Karşılaştır · Büyüteç ve renk seçici |
| Boşluk · , · . | Animasyonu oynat / duraklat · önceki / sonraki kare |
| Del · Ctrl+Z | Geri Dönüşüm Kutusu'na taşı · geri al |
| Ctrl+C · Ctrl+Shift+C · Ctrl+V | Görüntüyü kopyala · dosya yolunu kopyala · yapıştır |
| Ctrl+O · Ctrl+E · Ctrl+, | Aç · Dosya Gezgini'nde göster · Ayarlar |

## Kurulum

[Son sürümden](../../releases/latest) indirin:

- **`Glance-x.y.z-x64-setup.exe`** — önerilen. Yalnızca sizin kullanıcınız için kurulur (yönetici izni gerekmez), Glance'i *Birlikte aç* menüsüne ve *Ayarlar › Uygulamalar › Varsayılan uygulamalar* listesine ekler, Explorer küçük resimlerini etkinleştirir. Diğer uygulamalar gibi *Ayarlar › Uygulamalar*'dan kaldırılır.
- **`Glance-x.y.z-x64-portable.zip`** — istediğiniz yere açın ve `Glance.exe`'yi çalıştırın. İlk açılıştaki pencere aynı entegrasyonu önerir; `Glance.exe --unregister` ile geri alınır.
- **ARM64** sürümleri (Surface Pro X, Snapdragon dizüstüler) de yanlarında.

> Kurulum dosyası henüz kod imzalı değil, bu yüzden Windows SmartScreen ilk açılışta uyarabilir. **Ek bilgi → Yine de çalıştır**'ı seçin. Her sürüm bu depodan GitHub Actions ile derlenir; her indirmenin derleme kaydını kontrol edebilirsiniz.

**Gereksinimler:** Windows 10 sürüm 1809 veya üzeri ya da Windows 11. Başka hiçbir şey — .NET çalışma zamanı ve tüm decoder'lar dahildir.

### Glance'i varsayılan görüntüleyici yapmak

Varsayılan uygulamayı yalnızca siz seçebilirsiniz (Windows kuralı). Glance ilk açılışta *Ayarlar › Varsayılan uygulamalar* sayfasını doğrudan kendi bölümünde açmayı önerir (Windows 11); orada Glance'i seçip varsayılan yapın.

## Gizlilik

Glance hiçbir ağ bağlantısı kurmaz. Telemetri, güncelleme kontrolü ya da hesap yoktur. Tarayıcı yalnızca bilgi panelinde "Haritada aç"a tıkladığınızda açılır. Ayarlar, hata kayıtları ve geçici çalışma dosyaları yalnızca uygulamanın kendi klasöründeki `data\` altında tutulur; AppData, Temp veya Windows Son Kullanılanlar'da kalıntı bırakılmaz. Ctrl+V ile yapıştırılan görseller de oraya kaydedilir ve 30 gün değiştirilmezse silinir; saklamak istediğinizi *Farklı kaydet* ile kaydedin.

## Kaynaktan derleme

Gereksinimler: Windows, [.NET 10 SDK](https://dotnet.microsoft.com/download) ve Explorer küçük resim DLL'i için Visual Studio C++ derleme araçları (NativeAOT bağlayıcısı).

```bash
dotnet build src/Glance.App
```

GitHub Actions'ın yaptığıyla birebir aynı sürüm derlemesi (trim edilmiş, bağımsız, küçük resim eklentisiyle):

```bash
dotnet publish src/Glance.App -c Release -r win-x64 -o out/Glance
```

`main`'e uygulamayı değiştiren her merge otomatik olarak yeni bir sürüm yayınlar: `.github/workflows/release.yml` sıradaki sürüm numarasını seçer, testleri çalıştırır, x64 ve ARM64 kurulum dosyalarını ve taşınabilir zip'leri derleyip otomatik notlarla bir GitHub Release'e ekler. Varsayılan olarak patch artırılır; daha büyük bir sıçrama için PR'a `release:minor` (veya `enhancement`) ya da `release:major` etiketi koyun, sürüm çıkmadan merge etmek için `skip-release` kullanın. `Directory.Build.props` içindeki `<Version>` değerini yükseltmek veya `v1.0.0` gibi bir etiket push'lamak sürümü elle belirler.

## Nasıl yapıldı

| Proje | Ne yapar |
|---|---|
| `src/Glance.App` | WinUI 3 uygulaması: Win2D tuval, view model, tek örnek aktivasyonu, sistem kaydı |
| `src/Glance.Core` | Arayüzsüz: klasör gezinme ve dosya izleme, bellek sınırlı LRU önbellek, ön yükleme sırası, ayarlar |
| `src/Glance.Imaging` | Decoder'lar: WIC (üretilmiş COM ile), geri kalan her şey için Magick.NET, RAW önizleme tarayıcısı, metadata, düzenleme |
| `src/Glance.Thumbnails` | NativeAOT ile derlenen Explorer küçük resim eklentisi (Explorer'ın sürecine .NET yüklenmez) |

## Katkı

Hata bildirimleri ve pull request'ler memnuniyetle karşılanır. Çeviriler `src/Glance.App/Strings/<dil>/Resources.resw` dosyalarındadır; yeni bir dil eklemek için `en-US` klasörünü kopyalayın.

Bir güvenlik sorunu mu buldunuz? Lütfen issue açmak yerine [gizli olarak bildirin](../../security/advisories/new).

## Lisans

Glance, **GNU Genel Kamu Lisansı v3.0 veya sonrası** altında özgür yazılımdır — bkz. [LICENSE](LICENSE).
Glance adı ve logosu bu lisansın kapsamında değildir.
Birlikte gelen üçüncü taraf bileşenler ve lisansları: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
Ekran görüntüsündeki örnek fotoğraf [raw.pixls.us](https://raw.pixls.us) kaynaklıdır (CC0).
