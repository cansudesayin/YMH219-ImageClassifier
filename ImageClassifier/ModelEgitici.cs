using System.Diagnostics;
using Microsoft.ML;
using Microsoft.ML.Transforms;
using Microsoft.ML.Vision;

namespace ImageClassifier
{
    public record EgitimSonucu(int GoruntuSayisi, List<string> Etiketler, double Dogruluk, TimeSpan Sure);

    // Klasördeki etiketli görüntülerle ML.NET görüntü sınıflandırma modelini eğitir.
    // Veri seti düzeni: her alt klasör bir kategoridir (ör. Papatya/, Lale/, Ayçiçeği/)
    public class ModelEgitici
    {
        private static readonly string[] Uzantilar = { ".jpg", ".jpeg", ".png" };

        public event Action<string>? IlerlemeBildirildi;

        // Etiketlerin sırası modelin skor sırasıyla aynıdır; modelin yanında ayrı bir dosyada tutulur
        public static string EtiketDosyasi(string modelYolu) => Path.ChangeExtension(modelYolu, ".etiketler.txt");

        public static List<GoruntuGirdisi> VeriSetiniOku(string klasor)
        {
            if (!Directory.Exists(klasor))
                throw new DirectoryNotFoundException($"Veri seti klasörü bulunamadı: {klasor}");

            List<GoruntuGirdisi> goruntuler = new List<GoruntuGirdisi>();
            foreach (string altKlasor in Directory.GetDirectories(klasor))
            {
                string etiket = Path.GetFileName(altKlasor);
                foreach (string dosya in Directory.GetFiles(altKlasor))
                {
                    if (!Uzantilar.Contains(Path.GetExtension(dosya).ToLowerInvariant()))
                        continue;

                    goruntuler.Add(new GoruntuGirdisi
                    {
                        Image = File.ReadAllBytes(dosya),
                        Label = etiket,
                        ImagePath = dosya
                    });
                }
            }
            return goruntuler;
        }

        public EgitimSonucu Egit(string veriKlasoru, string modelYolu)
        {
            Stopwatch sure = Stopwatch.StartNew();

            Bildir("Veri seti okunuyor...");
            List<GoruntuGirdisi> goruntuler = VeriSetiniOku(veriKlasoru);
            List<string> etiketler = goruntuler.Select(g => g.Label).Distinct().OrderBy(e => e, StringComparer.Ordinal).ToList();

            if (etiketler.Count < 2)
                throw new InvalidOperationException(
                    "Veri setinde en az 2 kategori olmalı. Her kategori, içinde görüntüler bulunan ayrı bir alt klasör olmalıdır.");

            foreach (string etiket in etiketler)
                Bildir($"  {etiket}: {goruntuler.Count(g => g.Label == etiket)} görüntü");

            MLContext ml = new MLContext(seed: 1);
            IDataView veri = ml.Data.ShuffleRows(ml.Data.LoadFromEnumerable(goruntuler), seed: 1);

            // Etiket metni sayısal anahtara çevrilir (alfabetik sırayla; skor sırası etiket dosyasıyla aynı olur)
            var onIsleme = ml.Transforms.Conversion.MapValueToKey("LabelAsKey", "Label",
                keyOrdinality: ValueToKeyMappingEstimator.KeyOrdinality.ByValue);
            IDataView hazirVeri = onIsleme.Fit(veri).Transform(veri);

            // %80 eğitim, %20 doğrulama
            DataOperationsCatalog.TrainTestData bolum = ml.Data.TrainTestSplit(hazirVeri, testFraction: 0.2, seed: 1);

            string modelKlasoru = Path.GetDirectoryName(Path.GetFullPath(modelYolu))!;
            Directory.CreateDirectory(modelKlasoru);

            int bottleneckSayaci = 0;
            ImageClassificationTrainer.Options secenekler = new ImageClassificationTrainer.Options
            {
                FeatureColumnName = "Image",
                LabelColumnName = "LabelAsKey",
                Arch = ImageClassificationTrainer.Architecture.MobilenetV2,   // küçük ve hızlı, önceden eğitilmiş model
                Epoch = 30,
                BatchSize = 10,
                LearningRate = 0.01f,
                ValidationSet = bolum.TestSet,
                WorkspacePath = Path.Combine(modelKlasoru, "calisma"),
                MetricsCallback = metrik =>
                {
                    string satir = metrik.ToString();
                    // Özellik çıkarma aşaması her görüntü için satır yazar; günlük kısa kalsın diye 100'de biri gösterilir
                    if (!satir.Contains("Bottleneck") || bottleneckSayaci++ % 100 == 0)
                        Bildir(satir);
                }
            };

            var egitimHatti = ml.MulticlassClassification.Trainers.ImageClassification(secenekler)
                                .Append(ml.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

            Bildir("Model eğitiliyor (ilk çalıştırmada hazır MobileNetV2 modeli internetten indirilir)...");
            ITransformer model = egitimHatti.Fit(bolum.TrainSet);

            // Doğrulama kümesinde doğruluk hesaplanır
            IDataView tahminler = model.Transform(bolum.TestSet);
            List<TahminCiktisi> sonuclar = ml.Data.CreateEnumerable<TahminCiktisi>(tahminler, reuseRowObject: false).ToList();
            double dogruluk = sonuclar.Count == 0 ? 0 : sonuclar.Count(s => s.Label == s.PredictedLabel) / (double)sonuclar.Count;

            ml.Model.Save(model, bolum.TrainSet.Schema, modelYolu);
            File.WriteAllLines(EtiketDosyasi(modelYolu), etiketler);

            sure.Stop();
            Bildir($"Model kaydedildi: {modelYolu}");
            return new EgitimSonucu(goruntuler.Count, etiketler, dogruluk, sure.Elapsed);
        }

        private void Bildir(string mesaj)
        {
            IlerlemeBildirildi?.Invoke(mesaj);
        }
    }
}