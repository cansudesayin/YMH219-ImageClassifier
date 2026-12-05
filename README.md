# YMH219 - ML.NET ile Görüntü Sınıflandırma

Windows Forms ve **ML.NET** ile geliştirilmiş bir görüntü sınıflandırma uygulaması. Model, etiketli çiçek fotoğraflarıyla **transfer öğrenme** yöntemiyle kodla eğitilir; ardından uygulama seçilen bir görüntünün hangi kategoriye (Ayçiçeği, Lale, Papatya) ait olduğunu tahmin eder ve tüm kategorilerin olasılıklarını gösterir. Tek görüntü tahmininin yanında bir klasördeki tüm görüntüler toplu olarak tahmin edilip sonuçlar CSV dosyasına kaydedilebilir.

Bu proje **Nesne Tabanlı Programlama (YMH 219)** dersi ek uygulama ödevi kapsamında hazırlanmıştır.

## Kullanılan Teknolojiler

- **Dil:** C#
- **Platform:** .NET 10 (Windows Forms)
- **Geliştirme ortamı:** Visual Studio Community 2026
- **NuGet paketleri:**
  - `Microsoft.ML` 6.0.0
  - `Microsoft.ML.Vision` 6.0.0 (`ImageClassificationTrainer`, transfer öğrenme)
  - `SciSharp.TensorFlow.Redist` 2.10.0 (TensorFlow çalışma zamanı, CPU)
- **Model:** Önceden eğitilmiş **MobileNetV2** üzerine transfer öğrenme ile eğitilmiş çok sınıflı görüntü sınıflandırıcı

## Veri Seti ve Eğitim Ortamı

- **Veri seti:** TensorFlow'un açık **Flowers** veri seti (`flower_photos`, Flickr fotoğrafları, **CC-BY 2.0** lisanslı; lisans ve fotoğraf sahipleri arşivdeki `LICENSE.txt` dosyasında listelenir). İndirme adresi: https://storage.googleapis.com/download.tensorflow.org/example_images/flower_photos.tgz
- **Kullanılan kategoriler (3):** Ayçiçeği (`sunflowers`), Lale (`tulips`), Papatya (`daisy`)
- **Eğitim kümesi:** 2.101 görüntü (Ayçiçeği 689, Lale 789, Papatya 623); bunun %80'i eğitim, %20'si doğrulama için ayrıldı.
- **Ayrı test kümesi:** Her kategoriden 10'ar, toplam 30 görüntü eğitimden önce ayrıldı; model bu görüntüleri hiç görmedi.
- **Eğitim ortamı:** CPU (GPU kullanılmadı), dizüstü bilgisayar; eğitim süresi yaklaşık **2 dakika**.
- **Sonuçlar:** Doğrulama doğruluğu **%94,9**; ayrı test kümesinde doğruluk **%96,7 (29/30)**.

Veri seti boyutu ve lisans nedeniyle depoya eklenmemiştir; eğitilmiş model (`ImageClassifier/Model/model.zip`, ~22 MB) depoda bulunur.

## Kurulum ve Çalıştırma

**Gereksinimler:** Windows (64 bit), Visual Studio 2026 (".NET masaüstü geliştirme" iş yükü ile) ya da .NET 10 SDK.

1. Depoyu klonlayın:
   ```bash
   git clone https://github.com/cansudesayin/YMH219-ImageClassifier.git
   ```
2. `YMH219-ImageClassifier.slnx` dosyasını Visual Studio ile açın (NuGet paketleri otomatik geri yüklenir; TensorFlow paketi büyük olduğu için ilk geri yükleme birkaç dakika sürebilir) ve **F5** ile çalıştırın.

Komut satırından:

```bash
cd YMH219-ImageClassifier
dotnet run --project ImageClassifier
```

Uygulama açıldığında depodaki **hazır model** otomatik yüklenir; eğitim yapmadan tahmine başlanabilir.

**Modeli yeniden eğitmek için:**
1. Veri setini indirip açın. Bir klasör oluşturup içine her kategori için ayrı bir alt klasör koyun (klasör adı = kategori adı), ör. `cicek-veri-seti\Papatya`, `cicek-veri-seti\Lale`, `cicek-veri-seti\Ayçiçeği`.
2. Uygulamada **Modeli Eğit...** → bu klasörü seçin. İlk eğitimde hazır MobileNetV2 modeli internetten indirilir.
3. Eğitilen model `%APPDATA%\YMH219-ImageClassifier\model.zip` olarak kaydedilir ve sonraki açılışlarda hazır modelin yerine kullanılır.

## Temel Özellikler

- **Model eğitimi (kodla):** Seçilen klasördeki etiketli görüntülerle transfer öğrenme; eğitim arka planda çalışır (arayüz donmaz), ilerleme **Eğitim Günlüğü** sekmesinde izlenir; sonunda doğrulama doğruluğu ve süre gösterilir.
- **Model yükleme:** Açılışta eğitilen veya hazır model otomatik yüklenir; **Model Yükle...** ile başka bir model dosyası seçilebilir.
- **Tek görüntü tahmini:** Seçilen görüntü `PictureBox`'ta gösterilir; tahmin edilen kategori ve **güven skoru** renkli olarak (yüksek: yeşil, orta: turuncu, düşük: kırmızı) yazılır.
- **Tüm sınıfların güven skorları:** Her kategorinin olasılığı büyükten küçüğe, çubuk gösterimiyle listelenir.
- **Toplu tahmin:** Bir klasördeki (alt klasörler dahil) tüm görüntüler tahmin edilir. Görüntüler kategori adlı alt klasörlerdeyse klasör adı gerçek etiket kabul edilir, her satırda ✓/✗ gösterilir ve **doğruluk yüzdesi** hesaplanır. Bir satıra tıklanınca o görüntü ve skorları açılır.
- **Sonuçları kaydetme:** Toplu tahmin sonuçları Türkçe Excel'de doğrudan açılabilen **CSV** dosyasına kaydedilir.
- **Hata yönetimi:** Model veya etiket dosyası bulunamazsa ya da bozuksa, seçilen dosya geçerli bir görüntü değilse, veri setinde 2'den az kategori varsa, klasör okunamazsa veya dosya kaydedilemezse uygulama kapanmadan anlaşılır mesaj gösterilir. Toplu tahminde okunamayan bir görüntü işlemi durdurmaz. Eğitim sürerken pencerenin kapatılması engellenir.

## Sınıf Tasarımı

| Sınıf | Görevi |
|---|---|
| `GoruntuGirdisi` | Modelin girdisi: görüntünün ham baytları (`Image`), etiket (`Label`) ve dosya yolu |
| `TahminCiktisi` | Modelin çıktısı: tahmin edilen etiket (`PredictedLabel`) ve her kategorinin olasılığı (`Score`) |
| `ModelEgitici` | Klasörden veri setini okur, ML.NET eğitim hattını kurar (etiket → anahtar, `ImageClassificationTrainer`, anahtar → etiket), doğrulama doğruluğunu hesaplar, modeli ve etiket listesini kaydeder; ilerlemeyi `IlerlemeBildirildi` olayıyla bildirir |
| `EgitimSonucu` (record) | Eğitim sonucunu taşır: görüntü sayısı, kategoriler, doğruluk, süre |
| `GoruntuSiniflandirici` | Modeli yükler, `PredictionEngine` ile tahmin yapar; skorları etiketlerle eşleştirip `Tahmin` döndürür (`IDisposable`) |
| `Tahmin`, `SinifSkoru` (record) | Tahmin sonucu: etiket, güven ve tüm kategorilerin skorları |
| `Form1` | Arayüz: görüntü alanı, model / tek tahmin / toplu tahmin panelleri, eğitim günlüğü, durum çubuğu |

Eğitim ve toplu tahmin `async/await` ile arka planda çalışır; arka plandan gelen günlük mesajları `BeginInvoke` ile arayüz iş parçacığına aktarılır.

## Ekran Görüntüleri

**Toplu tahmin: modelin hiç görmediği 30 test görüntüsünde %96,7 doğruluk, seçilen görüntü ve tüm sınıf skorları**

![Toplu tahmin](ekran-goruntuleri/ekran1.png)

**Model eğitimi: eğitim günlüğünde epoch'lara göre doğruluk; doğrulama doğruluğu %94,9, süre 2 dakika**

![Model eğitimi](ekran-goruntuleri/ekran2.png)

**Düşük güvenli tahmin örneği: lale klasöründe yer alan ama aslında lale olmayan bir fotoğraf (mor sümbül); model kararsız kalır ve sonuç turuncu gösterilir**

![Düşük güven örneği](ekran-goruntuleri/ekran3.png)

## Bilinen Sınırlamalar ve Geliştirme Notları

- Model yalnızca eğitildiği 3 kategoriyi bilir; başka bir nesne veya çiçek gösterildiğinde de bu üç kategoriden birini seçer ("bilinmiyor" sınıfı yoktur). Bu durumda güven skoru genellikle düşük çıkar.
- Flowers veri setinde bazı hatalı etiketlenmiş fotoğraflar bulunur (ör. lale klasöründeki sümbül fotoğrafı); test kümesindeki tek yanlış tahmin bu fotoğraftır.
- `ImageClassificationTrainer` TensorFlow kullandığı için uygulama yalnızca **64 bit Windows**'ta çalışır ve TensorFlow paketi büyüktür. Eğitim CPU ile yapılmıştır; ilk eğitimde önceden eğitilmiş MobileNetV2 modeli için internet bağlantısı gerekir.
- `Microsoft.ML.Vision` 6.0 ile `SciSharp.TensorFlow.Redist` **2.10.0** sürümü kullanılmalıdır; eski 2.3.1 sürümü "TF_StringInit" hatası verir.
- Desteklenen görüntü biçimleri: `.jpg`, `.jpeg`, `.png`.
- İleride eklenebilecekler: "bilinmiyor" için güven eşiği, daha fazla kategori, karışıklık matrisi (confusion matrix) gösterimi, eğitim sırasında iptal düğmesi.

## Öğrenci Bilgileri

- **Ad Soyad:** Cansude Sayın
- **Öğrenci No:** 250541096
- **Ders:** Nesne Tabanlı Programlama (YMH 219)
