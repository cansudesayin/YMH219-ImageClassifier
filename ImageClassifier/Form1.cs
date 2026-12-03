using System.Text;

namespace ImageClassifier
{
    public partial class Form1 : Form
    {
        private static readonly string[] GoruntuUzantilari = { ".jpg", ".jpeg", ".png" };

        // Uygulamada eğitilen model kullanıcının AppData klasörüne kaydedilir
        private static readonly string KullaniciModelYolu = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YMH219-ImageClassifier", "model.zip");

        // Depoyla birlikte gelen hazır model (varsa)
        private static readonly string HazirModelYolu = Path.Combine(AppContext.BaseDirectory, "Model", "model.zip");

        private record TopluSonuc(string Dosya, string Gercek, string Tahmin, float Guven, bool? Dogru);

        private readonly GoruntuSiniflandirici siniflandirici = new GoruntuSiniflandirici();
        private readonly List<TopluSonuc> topluSonuclar = new List<TopluSonuc>();
        private bool mesgul;   // eğitim veya toplu tahmin sürerken true

        // Görüntü alanı ve alt sekmeler
        private readonly SplitContainer bolme = new SplitContainer();
        private readonly PictureBox resim = new PictureBox();
        private readonly TabControl sekmeler = new TabControl();
        private readonly TabPage sekmeToplu = new TabPage("Toplu Tahmin Sonuçları");
        private readonly TabPage sekmeGunluk = new TabPage("Eğitim Günlüğü");
        private readonly ListView lstToplu = new ListView();
        private readonly TextBox txtGunluk = new TextBox();

        // Model
        private readonly Label lblModelDurum = new Label();
        private readonly Button btnModelYukle = new Button();
        private readonly Button btnEgit = new Button();

        // Tek görüntü tahmini
        private readonly Button btnGorselSec = new Button();
        private readonly Label lblSonuc = new Label();
        private readonly ListView lstSkorlar = new ListView();

        // Toplu tahmin
        private readonly Button btnKlasor = new Button();
        private readonly Button btnKaydet = new Button();
        private readonly Label lblTopluOzet = new Label();

        private readonly StatusStrip durumCubugu = new StatusStrip();
        private readonly ToolStripStatusLabel lblDurum = new ToolStripStatusLabel();
        private readonly ToolStripProgressBar prgIslem = new ToolStripProgressBar();

        public Form1()
        {
            InitializeComponent();
            ArayuzuOlustur();

            Shown += (s, e) =>
            {
                bolme.SplitterDistance = Math.Max(150, bolme.Height * 6 / 10);
                BaslangicModeliniYukle();
            };

            FormClosing += (s, e) =>
            {
                if (mesgul)
                {
                    MessageBox.Show("Devam eden bir işlem var. Lütfen bitmesini bekleyin.", "İşlem sürüyor",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                    e.Cancel = true;
                    return;
                }
                siniflandirici.Dispose();
            };
        }

        // ---------- Arayüz ----------

        private void ArayuzuOlustur()
        {
            Text = "Görüntü Sınıflandırma (ML.NET) - YMH219";
            ClientSize = new Size(1150, 740);
            MinimumSize = new Size(950, 620);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);

            resim.Dock = DockStyle.Fill;
            resim.SizeMode = PictureBoxSizeMode.Zoom;
            resim.BackColor = Color.FromArgb(30, 30, 30);

            lstToplu.Dock = DockStyle.Fill;
            lstToplu.View = View.Details;
            lstToplu.FullRowSelect = true;
            lstToplu.GridLines = true;
            lstToplu.Columns.Add("Dosya", 230);
            lstToplu.Columns.Add("Gerçek", 100);
            lstToplu.Columns.Add("Tahmin", 100);
            lstToplu.Columns.Add("Güven", 80);
            lstToplu.Columns.Add("Sonuç", 70);
            lstToplu.SelectedIndexChanged += LstToplu_SelectedIndexChanged;
            sekmeToplu.Controls.Add(lstToplu);

            txtGunluk.Dock = DockStyle.Fill;
            txtGunluk.Multiline = true;
            txtGunluk.ReadOnly = true;
            txtGunluk.ScrollBars = ScrollBars.Vertical;
            txtGunluk.Font = new Font("Consolas", 9F);
            txtGunluk.BackColor = Color.White;
            sekmeGunluk.Controls.Add(txtGunluk);

            sekmeler.Dock = DockStyle.Fill;
            sekmeler.TabPages.Add(sekmeToplu);
            sekmeler.TabPages.Add(sekmeGunluk);

            bolme.Dock = DockStyle.Fill;
            bolme.Orientation = Orientation.Horizontal;
            bolme.Panel1.Controls.Add(resim);
            bolme.Panel2.Controls.Add(sekmeler);

            // Model
            lblModelDurum.AutoSize = false;
            lblModelDurum.Size = new Size(295, 66);
            lblModelDurum.Font = new Font("Segoe UI", 9F);

            btnModelYukle.Text = "Model Yükle...";
            btnModelYukle.Size = new Size(140, 34);
            btnModelYukle.Click += BtnModelYukle_Click;

            btnEgit.Text = "Modeli Eğit...";
            btnEgit.Size = new Size(140, 34);
            btnEgit.Click += BtnEgit_Click;

            // Tek görüntü tahmini
            btnGorselSec.Text = "Görüntü Seç ve Tahmin Et...";
            btnGorselSec.Size = new Size(295, 36);
            btnGorselSec.Click += BtnGorselSec_Click;

            lblSonuc.AutoSize = false;
            lblSonuc.Size = new Size(295, 70);
            lblSonuc.TextAlign = ContentAlignment.MiddleCenter;
            lblSonuc.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lblSonuc.BorderStyle = BorderStyle.FixedSingle;
            lblSonuc.BackColor = Color.White;
            lblSonuc.Text = "-";

            lstSkorlar.Size = new Size(295, 125);
            lstSkorlar.View = View.Details;
            lstSkorlar.FullRowSelect = true;
            lstSkorlar.Columns.Add("Kategori", 100);
            lstSkorlar.Columns.Add("Olasılık", 75);
            lstSkorlar.Columns.Add("", 95);

            // Toplu tahmin
            btnKlasor.Text = "Klasörü Tahmin Et...";
            btnKlasor.Size = new Size(295, 34);
            btnKlasor.Click += BtnKlasor_Click;

            btnKaydet.Text = "Sonuçları Kaydet (CSV)";
            btnKaydet.Size = new Size(295, 34);
            btnKaydet.Click += BtnKaydet_Click;

            lblTopluOzet.AutoSize = false;
            lblTopluOzet.Size = new Size(295, 44);
            lblTopluOzet.Font = new Font("Segoe UI", 9F, FontStyle.Italic);
            lblTopluOzet.ForeColor = Color.DimGray;

            FlowLayoutPanel sag = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 345,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(6)
            };
            sag.Controls.Add(Grup("Model", 155, lblModelDurum, Satir(btnModelYukle, btnEgit)));
            sag.Controls.Add(Grup("Tek Görüntü Tahmini", 305, btnGorselSec, lblSonuc, lstSkorlar));
            sag.Controls.Add(Grup("Toplu Tahmin", 180, btnKlasor, btnKaydet, lblTopluOzet));

            lblDurum.Spring = false;
            lblDurum.TextAlign = ContentAlignment.MiddleLeft;
            lblDurum.Text = "Hazır";
            prgIslem.Size = new Size(160, 16);
            prgIslem.Visible = false;
            durumCubugu.Items.Add(lblDurum);
            durumCubugu.Items.Add(prgIslem);

            Controls.Add(bolme);
            Controls.Add(sag);
            Controls.Add(durumCubugu);
        }

        private static GroupBox Grup(string baslik, int yukseklik, params Control[] kontroller)
        {
            FlowLayoutPanel ic = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            ic.Controls.AddRange(kontroller);
            GroupBox grp = new GroupBox { Text = baslik, Width = 325, Height = yukseklik, Padding = new Padding(8) };
            grp.Controls.Add(ic);
            return grp;
        }

        private static FlowLayoutPanel Satir(params Control[] kontroller)
        {
            FlowLayoutPanel satir = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            foreach (Control kontrol in kontroller) kontrol.AutoSize = true;
            satir.Controls.AddRange(kontroller);
            return satir;
        }

        // ---------- Model ----------

        private void BaslangicModeliniYukle()
        {
            string? yol = File.Exists(KullaniciModelYolu) ? KullaniciModelYolu
                        : File.Exists(HazirModelYolu) ? HazirModelYolu
                        : null;

            if (yol == null)
            {
                lblModelDurum.Text = "Model yok.\n'Modeli Eğit...' ile eğitin veya 'Model Yükle...' ile bir model seçin.";
                lblModelDurum.ForeColor = Color.Firebrick;
                DurumYaz("Model bulunamadı.");
                DurumlariGuncelle();
                return;
            }
            ModeliYukle(yol);
        }

        private void ModeliYukle(string yol)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                siniflandirici.Yukle(yol);

                string kaynak = yol == KullaniciModelYolu ? "eğitilen model"
                              : yol == HazirModelYolu ? "hazır model"
                              : Path.GetFileName(yol);
                lblModelDurum.Text = $"Model yüklendi ({kaynak}).\nKategoriler: {string.Join(", ", siniflandirici.Etiketler)}";
                lblModelDurum.ForeColor = Color.SeaGreen;
                DurumYaz($"Model yüklendi: {yol}");
            }
            catch (FileNotFoundException ex)
            {
                MessageBox.Show($"{ex.Message}\n\n{ex.FileName}", "Model bulunamadı",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)   // bozuk veya uyumsuz model dosyasında ML.NET farklı türde hatalar fırlatabilir
            {
                MessageBox.Show($"Model dosyası okunamadı. Dosya bozuk veya bu uygulamayla uyumsuz olabilir.\n\nAyrıntı: {ex.Message}",
                                "Model hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
                DurumlariGuncelle();
            }
        }

        private void BtnModelYukle_Click(object? sender, EventArgs e)
        {
            using OpenFileDialog dlg = new OpenFileDialog
            {
                Title = "Model dosyası seç",
                Filter = "ML.NET modeli (*.zip)|*.zip"
            };
            if (dlg.ShowDialog() == DialogResult.OK)
                ModeliYukle(dlg.FileName);
        }

        private async void BtnEgit_Click(object? sender, EventArgs e)
        {
            using FolderBrowserDialog dlg = new FolderBrowserDialog
            {
                Description = "Veri seti klasörünü seçin (her alt klasör bir kategori olmalı)",
                UseDescriptionForTitle = true
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            if (MessageBox.Show("Eğitim, veri setinin büyüklüğüne ve bilgisayara göre birkaç dakika sürebilir. Başlatılsın mı?",
                                "Modeli eğit", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            txtGunluk.Clear();
            sekmeler.SelectedTab = sekmeGunluk;
            MesgulModu(true, "Model eğitiliyor...");

            ModelEgitici egitici = new ModelEgitici();
            egitici.IlerlemeBildirildi += GunlugeYaz;

            try
            {
                // Eğitim uzun sürdüğü için arka planda çalışır; arayüz donmaz
                EgitimSonucu sonuc = await Task.Run(() => egitici.Egit(dlg.SelectedPath, KullaniciModelYolu));

                GunlugeYaz($"Eğitim tamamlandı. Doğrulama doğruluğu: %{sonuc.Dogruluk * 100:0.0}, süre: {sonuc.Sure:mm\\:ss}");
                MesgulModu(false, "");
                ModeliYukle(KullaniciModelYolu);

                MessageBox.Show($"Eğitim tamamlandı.\n\nGörüntü sayısı: {sonuc.GoruntuSayisi}\n" +
                                $"Kategoriler: {string.Join(", ", sonuc.Etiketler)}\n" +
                                $"Doğrulama doğruluğu: %{sonuc.Dogruluk * 100:0.0}\n" +
                                $"Süre: {sonuc.Sure:mm\\:ss}",
                                "Eğitim tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)   // klasör, dosya, TensorFlow veya ML.NET kaynaklı tüm hatalar kullanıcıya bildirilir
            {
                GunlugeYaz($"HATA: {ex.Message}");
                MessageBox.Show($"Model eğitilemedi.\n\nAyrıntı: {ex.Message}", "Eğitim hatası",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                MesgulModu(false, "");
            }
        }

        // ---------- Tek görüntü tahmini ----------

        private void BtnGorselSec_Click(object? sender, EventArgs e)
        {
            using OpenFileDialog dlg = new OpenFileDialog
            {
                Title = "Görüntü seç",
                Filter = "Görüntü dosyaları (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
            };
            if (dlg.ShowDialog() == DialogResult.OK)
                TekGoruntuTahmin(dlg.FileName);
        }

        private void TekGoruntuTahmin(string yol)
        {
            if (!siniflandirici.Yuklu)
            {
                MessageBox.Show("Önce bir model yükleyin veya eğitin.", "Model yok",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!GoruntuyuGoster(yol)) return;

            try
            {
                Tahmin tahmin = siniflandirici.TahminEt(yol);
                SonucuGoster(tahmin);
                DurumYaz($"{Path.GetFileName(yol)} → {tahmin.Etiket} (%{tahmin.Guven * 100:0.0})");
            }
            catch (Exception ex)   // dosya okuma veya model kaynaklı hatalar
            {
                MessageBox.Show($"Tahmin yapılamadı.\n\nAyrıntı: {ex.Message}", "Tahmin hatası",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Görüntüyü dosyayı kilitlemeden PictureBox'ta gösterir; geçersiz dosyada false döner
        private bool GoruntuyuGoster(string yol)
        {
            try
            {
                using FileStream akis = File.OpenRead(yol);
                using Image gecici = Image.FromStream(akis);
                Image yeni = new Bitmap(gecici);

                Image? eski = resim.Image;
                resim.Image = yeni;
                eski?.Dispose();
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is OutOfMemoryException)
            {
                MessageBox.Show($"Görüntü açılamadı. Dosya bulunamadı, bozuk ya da geçerli bir görüntü değil.\n\n{yol}",
                                "Geçersiz görüntü", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void SonucuGoster(Tahmin tahmin)
        {
            lblSonuc.Text = $"{tahmin.Etiket}\nGüven: %{tahmin.Guven * 100:0.0}";
            lblSonuc.ForeColor = tahmin.Guven >= 0.7f ? Color.SeaGreen
                               : tahmin.Guven >= 0.4f ? Color.DarkOrange
                               : Color.Firebrick;

            // Tüm kategorilerin olasılıkları (büyükten küçüğe)
            lstSkorlar.Items.Clear();
            foreach (SinifSkoru skor in tahmin.TumSkorlar)
            {
                ListViewItem satir = new ListViewItem(skor.Etiket);
                satir.SubItems.Add($"%{skor.Olasilik * 100:0.0}");
                satir.SubItems.Add(new string('█', (int)Math.Round(skor.Olasilik * 12)));
                lstSkorlar.Items.Add(satir);
            }
        }

        // ---------- Toplu tahmin ----------

        private async void BtnKlasor_Click(object? sender, EventArgs e)
        {
            if (!siniflandirici.Yuklu) return;

            using FolderBrowserDialog dlg = new FolderBrowserDialog
            {
                Description = "Tahmin edilecek görüntülerin bulunduğu klasörü seçin",
                UseDescriptionForTitle = true
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            string klasor = dlg.SelectedPath;
            string[] dosyalar;
            try
            {
                dosyalar = Directory.GetFiles(klasor, "*.*", SearchOption.AllDirectories)
                                    .Where(GoruntuDosyasiMi)
                                    .OrderBy(d => d)
                                    .ToArray();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show($"Klasör okunamadı.\n\nAyrıntı: {ex.Message}", "Klasör hatası",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (dosyalar.Length == 0)
            {
                MessageBox.Show("Seçilen klasörde görüntü (.jpg, .jpeg, .png) bulunamadı.", "Görüntü yok",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            lstToplu.Items.Clear();
            topluSonuclar.Clear();
            sekmeler.SelectedTab = sekmeToplu;
            MesgulModu(true, $"{dosyalar.Length} görüntü tahmin ediliyor...");
            prgIslem.Style = ProgressBarStyle.Continuous;
            prgIslem.Maximum = dosyalar.Length;
            prgIslem.Value = 0;

            int etiketli = 0, dogru = 0, hatali = 0;
            try
            {
                foreach (string dosya in dosyalar)
                {
                    // Görüntü seçilen klasörün bir alt klasöründeyse, alt klasörün adı gerçek etiket kabul edilir
                    string? ust = Path.GetDirectoryName(dosya);
                    bool altKlasorde = ust != null && !string.Equals(Path.GetFullPath(ust).TrimEnd('\\'),
                                                                     Path.GetFullPath(klasor).TrimEnd('\\'),
                                                                     StringComparison.OrdinalIgnoreCase);
                    string gercek = altKlasorde ? Path.GetFileName(ust!) : "-";

                    TopluSonuc sonuc;
                    try
                    {
                        Tahmin tahmin = await Task.Run(() => siniflandirici.TahminEt(dosya));
                        bool? dogruMu = siniflandirici.Etiketler.Contains(gercek) ? tahmin.Etiket == gercek : null;
                        if (dogruMu.HasValue)
                        {
                            etiketli++;
                            if (dogruMu.Value) dogru++;
                        }
                        sonuc = new TopluSonuc(dosya, gercek, tahmin.Etiket, tahmin.Guven, dogruMu);
                    }
                    catch (Exception ex)   // bozuk bir görüntü toplu işlemi durdurmaz
                    {
                        hatali++;
                        sonuc = new TopluSonuc(dosya, gercek, "HATA", 0, null);
                        GunlugeYaz($"{Path.GetFileName(dosya)} tahmin edilemedi: {ex.Message}");
                    }

                    topluSonuclar.Add(sonuc);
                    lstToplu.Items.Add(TopluSatir(sonuc));
                    prgIslem.Value++;
                }
            }
            finally
            {
                MesgulModu(false, "");
            }

            string ozet = $"{topluSonuclar.Count} görüntü tahmin edildi.";
            if (etiketli > 0)
                ozet += $" Doğruluk: %{dogru * 100.0 / etiketli:0.0} ({dogru}/{etiketli})";
            if (hatali > 0)
                ozet += $" Okunamayan: {hatali}";
            lblTopluOzet.Text = ozet;
            DurumYaz(ozet);
            DurumlariGuncelle();
        }

        private static bool GoruntuDosyasiMi(string dosya)
        {
            return GoruntuUzantilari.Contains(Path.GetExtension(dosya).ToLowerInvariant());
        }

        private static ListViewItem TopluSatir(TopluSonuc s)
        {
            ListViewItem satir = new ListViewItem(Path.GetFileName(s.Dosya)) { Tag = s.Dosya };
            satir.SubItems.Add(s.Gercek);
            satir.SubItems.Add(s.Tahmin);
            satir.SubItems.Add(s.Tahmin == "HATA" ? "-" : $"%{s.Guven * 100:0.0}");
            satir.SubItems.Add(s.Dogru == null ? "-" : s.Dogru.Value ? "✓" : "✗");

            if (s.Dogru == false || s.Tahmin == "HATA")
                satir.ForeColor = Color.Firebrick;
            else if (s.Dogru == true)
                satir.ForeColor = Color.SeaGreen;
            return satir;
        }

        // Toplu sonuçlarda bir satıra tıklanınca o görüntü ve tüm skorları gösterilir
        private void LstToplu_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (mesgul || lstToplu.SelectedItems.Count == 0) return;
            if (lstToplu.SelectedItems[0].Tag is string yol)
                TekGoruntuTahmin(yol);
        }

        private void BtnKaydet_Click(object? sender, EventArgs e)
        {
            if (topluSonuclar.Count == 0) return;

            using SaveFileDialog dlg = new SaveFileDialog
            {
                Filter = "CSV dosyası (*.csv)|*.csv",
                FileName = $"tahmin-sonuclari-{DateTime.Now:yyyyMMdd-HHmm}.csv"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            try
            {
                // UTF-8 (BOM'lu) ve ';' ayraçlı: Türkçe Excel'de doğrudan açılır
                using (StreamWriter yazici = new StreamWriter(dlg.FileName, false, new UTF8Encoding(true)))
                {
                    yazici.WriteLine("Dosya;Gerçek Etiket;Tahmin;Güven (%);Doğru mu");
                    foreach (TopluSonuc s in topluSonuclar)
                    {
                        string dogruMu = s.Dogru == null ? "-" : s.Dogru.Value ? "Evet" : "Hayır";
                        yazici.WriteLine($"{s.Dosya};{s.Gercek};{s.Tahmin};{s.Guven * 100:0.0};{dogruMu}");
                    }
                    yazici.WriteLine();
                    yazici.WriteLine(lblTopluOzet.Text);
                }
                MessageBox.Show("Tahmin sonuçları kaydedildi.", "Kaydedildi",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show($"Dosya kaydedilemedi.\n\nAyrıntı: {ex.Message}", "Kayıt hatası",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ---------- Durum ----------

        private void MesgulModu(bool durum, string mesaj)
        {
            mesgul = durum;
            prgIslem.Visible = durum;
            if (durum)
            {
                prgIslem.Style = ProgressBarStyle.Marquee;
                DurumYaz(mesaj);
            }
            Cursor = durum ? Cursors.AppStarting : Cursors.Default;
            DurumlariGuncelle();
        }

        private void DurumlariGuncelle()
        {
            btnModelYukle.Enabled = !mesgul;
            btnEgit.Enabled = !mesgul;
            btnGorselSec.Enabled = !mesgul && siniflandirici.Yuklu;
            btnKlasor.Enabled = !mesgul && siniflandirici.Yuklu;
            btnKaydet.Enabled = !mesgul && topluSonuclar.Count > 0;
        }

        private void DurumYaz(string mesaj)
        {
            lblDurum.Text = mesaj;
        }

        // Eğitim sınıfı ilerleme mesajlarını arka plan iş parçacığından gönderir;
        // metin kutusu yalnızca arayüz iş parçacığında güncellenir
        private void GunlugeYaz(string mesaj)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => GunlugeYaz(mesaj)));
                return;
            }
            txtGunluk.AppendText($"[{DateTime.Now:HH:mm:ss}] {mesaj}{Environment.NewLine}");
        }
    }
}