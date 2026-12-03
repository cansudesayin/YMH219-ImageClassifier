namespace ImageClassifier
{
    // Modele verilen girdi: görüntünün ham baytları ve (eğitimde) kategori etiketi
    public class GoruntuGirdisi
    {
        public byte[] Image { get; set; } = Array.Empty<byte>();
        public string Label { get; set; } = "";
        public string ImagePath { get; set; } = "";
    }

    // Modelin çıktısı: tahmin edilen etiket ve her kategori için olasılık
    public class TahminCiktisi
    {
        public string ImagePath { get; set; } = "";
        public string Label { get; set; } = "";
        public string PredictedLabel { get; set; } = "";
        public float[] Score { get; set; } = Array.Empty<float>();
    }
}