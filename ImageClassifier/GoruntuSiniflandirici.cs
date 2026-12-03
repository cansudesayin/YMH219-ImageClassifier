using Microsoft.ML;

namespace ImageClassifier
{
    public record SinifSkoru(string Etiket, float Olasilik);

    public record Tahmin(string Etiket, float Guven, List<SinifSkoru> TumSkorlar);

    // Eğitilmiş modeli yükler ve verilen görüntünün kategorisini tahmin eder
    public class GoruntuSiniflandirici : IDisposable
    {
        private readonly MLContext ml = new MLContext();
        private PredictionEngine<GoruntuGirdisi, TahminCiktisi>? motor;
        private string[] etiketler = Array.Empty<string>();

        public bool Yuklu => motor != null;
        public string? ModelYolu { get; private set; }
        public IReadOnlyList<string> Etiketler => etiketler;

        public void Yukle(string modelYolu)
        {
            if (!File.Exists(modelYolu))
                throw new FileNotFoundException("Model dosyası bulunamadı.", modelYolu);

            string etiketDosyasi = ModelEgitici.EtiketDosyasi(modelYolu);
            if (!File.Exists(etiketDosyasi))
                throw new FileNotFoundException("Modelin etiket dosyası bulunamadı.", etiketDosyasi);

            ITransformer model = ml.Model.Load(modelYolu, out _);
            PredictionEngine<GoruntuGirdisi, TahminCiktisi> yeniMotor =
                ml.Model.CreatePredictionEngine<GoruntuGirdisi, TahminCiktisi>(model);

            motor?.Dispose();
            motor = yeniMotor;
            etiketler = File.ReadAllLines(etiketDosyasi).Where(s => s.Trim() != "").ToArray();
            ModelYolu = modelYolu;
        }

        public Tahmin TahminEt(string goruntuYolu)
        {
            if (motor == null)
                throw new InvalidOperationException("Önce bir model yüklenmelidir.");

            byte[] veri = File.ReadAllBytes(goruntuYolu);
            TahminCiktisi cikti = motor.Predict(new GoruntuGirdisi { Image = veri, ImagePath = goruntuYolu });

            // Score dizisinin i. elemanı, etiket dosyasındaki i. kategorinin olasılığıdır
            List<SinifSkoru> skorlar = cikti.Score
                .Select((olasilik, i) => new SinifSkoru(i < etiketler.Length ? etiketler[i] : $"Sınıf {i}", olasilik))
                .OrderByDescending(s => s.Olasilik)
                .ToList();

            float guven = skorlar.Count > 0 ? skorlar[0].Olasilik : 0;
            return new Tahmin(cikti.PredictedLabel, guven, skorlar);
        }

        public void Dispose()
        {
            motor?.Dispose();
            motor = null;
        }
    }
}