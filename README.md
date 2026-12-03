# YMH219-ImageClassifier — ML.NET ile Görüntü Sınıflandırma Uygulaması

**Öğrenci Adı-Soyadı:** Amine Ceren Yiğit  
**Öğrenci Numarası:** 250541048  
**Ders:** Nesne Tabanlı Programlama (YMH 219)  
**GitHub:** [aminecyigit-bot](https://github.com/aminecyigit-bot)

---

## 1. Proje Adı ve Kısa Açıklama
**YMH219-ImageClassifier**, C# Windows Forms ve **ML.NET** (`Microsoft.ML` & `Microsoft.ML.ImageAnalytics`) kullanılarak geliştirilen, etiketli görüntü veri setleri üzerinde çok sınıflı makine öğrenmesi modeli eğiten ve seçilen tekil veya toplu görüntülerin hangi kategoriye ait olduğunu olasılık dağılımıyla birlikte tahmin eden masaüstü uygulamasıdır.

---

## 2. Kullanılan Teknoloji / NuGet Paketleri
* **Programlama Dili ve Arayüz Çatısı:** C# / .NET Windows Forms (WinForms — `x64` hedef platformu)
* **Makine Öğrenmesi Kütüphaneleri:** `Microsoft.ML`, `Microsoft.ML.ImageAnalytics`
* **ML.NET Eğitim Hattı (Pipeline):** `MapValueToKey` $\rightarrow$ `LoadImages` $\rightarrow$ `ResizeImages` (64×64) $\rightarrow$ `ExtractPixels` (RGB) $\rightarrow$ `LbfgsMaximumEntropy` $\rightarrow$ `MapKeyToValue`
* **Geliştirme Ortamı:** Visual Studio & Git/GitHub

---

## 3. Veri Seti ve Eğitim Ortamı Bilgileri
* **Kullanılan Veri Seti:** Kaggle *Flowers Recognition* veri seti (5 kategori, toplam **4.302** adet etiketli görüntü):
  * `dandelion` (Karahindiba): **1.049** görüntü
  * `tulip` (Lale): **981** görüntü
  * `rose` (Gül): **781** görüntü
  * `daisy` (Papatya): **761** görüntü
  * `sunflower` (Ayçiçeği): **730** görüntü
* **Eğitim Ortamı:** CPU tabanlı yerel eğitim (`x64` mimarisi, `LbfgsMaximumEntropy` çok sınıflı sınıflandırıcı). Eğitilen model çalışma dizinine `image_classifier_model.zip` olarak kaydedilir ve sonraki açılışlarda yeniden eğitime gerek kalmadan otomatik yüklenir.

---

## 4. Uygulamanın Temel Özellikleri
* **Dinamik Veri Seti Klasöründen Model Eğitimi:** İçinde en az 2 (bu projede 5) kategori alt klasörü bulunan herhangi bir veri seti dizini seçilerek uygulama içinden doğrudan ML.NET modeli eğitilebilir.
* **Tekli Görüntü Tahmini ve Görsel Önizleme:** Kullanıcının seçtiği görüntü `PictureBox` üzerinde ölçekli olarak gösterilir; en yüksek olasılıklı kategori ve güven yüzdesi (`%`) üst bilgi kartında sunulur.
* **Tüm Sınıfların Güven Skorları (Olasılık Dağılımı):** Tahmin edilen görüntü için modeldeki tüm kategorilerin olasılık yüzdeleri özel çizimli ilerleme çubuklarıyla (progress bar) azalan sırada listelenir.
* **Klasör Bazlı Toplu Tahmin:** Seçilen bir klasördeki tüm desteklenen görüntüler (`.jpg`, `.jpeg`, `.png`, `.bmp`) tek seferde sınıflandırılır ve tıklanabilir **Tahmin Geçmişi** listesine eklenir.
* **Tahmin Sonuçlarını Dosyaya Kaydetme:** Yapılan tekil ve toplu tahmin sonuçları tüm sınıf olasılıklarıyla birlikte `.csv` veya `.txt` raporu olarak dışa aktarılabilir.
* **Hata Yönetimi:** Geçersiz/eksik dosya, boş veri seti veya henüz eğitilmemiş model durumlarında kullanıcıya açıklayıcı uyarı mesajları verilir.

---

## 5. Kurulum ve Çalıştırma Adımları
1. Depoyu bilgisayarınıza klonlayın:
   ```bash
   git clone [https://github.com/aminecyigit-bot/YMH219-ImageClassifier.git](https://github.com/aminecyigit-bot/YMH219-ImageClassifier.git)
   ```
2. `YMH219-ImageClassifier.sln` dosyasını Visual Studio ile açın ve hedef platformun **`x64`** olduğundan emin olun.
3. NuGet paketlerinin (`Microsoft.ML` ve `Microsoft.ML.ImageAnalytics`) yüklü olduğunu doğrulayın.
4. `F5` tuşuna basarak uygulamayı çalıştırın:
   * Sağ üstteki **Veri Seti Klasöründen Eğit** butonuyla kategori alt klasörlerini içeren veri seti dizinini seçip modeli eğitin.
   * **Görüntü Seç** ile tekil tahmin veya **Klasörü Toplu Tahmin Et** ile çoklu tahmin alarak sonuçları inceleyin ve **Sonuçları Kaydet** ile raporlayın.

---

## 6. Ekran Görüntüleri

### Tekli Görüntü Sınıflandırma ve Tüm Sınıf Olasılık Dağılımı
![Tekli Görüntü Tahmini](screenshots/mlnet_single_prediction.png)

### Klasör Bazlı Toplu Tahmin ve Tahmin Geçmişi
![Toplu Tahmin ve Sonuçlar](screenshots/mlnet_batch_and_export.png)

---

## 7. Bilinen Sınırlamalar / Geliştirme Notları
* **Teknik Sınırlama:** Kullanılan ML.NET hattı 64×64 çözünürlükte piksel/renk öznitelikleriyle `LbfgsMaximumEntropy` algoritmasını çalıştırdığı için arka plan karmaşıklığı yüksek veya renk dağılımı birbirine çok benzeyen çiçek türlerinde (örneğin pembe tonlu papatya ve gül görsellerinde) ikincil sınıf olasılıkları yaklaşabilir.
* **Geliştirme Önerisi:** Daha derin uzamsal özellik çıkarımı için `Microsoft.ML.Vision` (Transfer Learning / ResNet) entegrasyonu eklenerek yüksek çözünürlüklü nesne ayrımlarında doğruluk oranı artırılabilir.
* Büyük boyutlu veri setleri ve derlenen model dosyaları (`.zip`) `.gitignore` kurallarıyla sürüm kontrolü dışında tutulmuştur.