using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using YMH219_ImageClassifier.Models;
using YMH219_ImageClassifier.Services;

namespace YMH219_ImageClassifier
{
    public partial class Form1 : Form
    {
        private readonly ImageClassifierService _classifierService = new();
        private readonly ToolTip _toolTip = new();
        private readonly List<ClassificationResult> _predictionHistory = new();

        // Sol Panel Kontrolleri
        private PictureBox picPreview = null!;
        private Label lblTopPrediction = null!;
        private Button btnSelectImage = null!;
        private Button btnBatchFolder = null!;
        private Button btnExportResults = null!;
        private Button btnClearHistory = null!;

        // Sağ Panel Kontrolleri
        private Label lblModelStatus = null!;
        private Button btnTrainDataset = null!;
        private Button btnOpenSampleDir = null!;
        private ListBox lstAllClassScores = null!;
        private ListBox lstPredictionHistory = null!;
        private Label lblStatus = null!;

        // Renk Paleti
        private readonly Color _clrBg = Color.FromArgb(238, 242, 247);
        private readonly Color _clrCard = Color.White;
        private readonly Color _clrPrimary = Color.FromArgb(37, 99, 235);
        private readonly Color _clrSuccess = Color.FromArgb(16, 148, 92);
        private readonly Color _clrPurple = Color.FromArgb(109, 40, 217);
        private readonly Color _clrAmber = Color.FromArgb(217, 119, 6);
        private readonly Color _clrDanger = Color.FromArgb(220, 38, 38);
        private readonly Color _clrTextDark = Color.FromArgb(30, 41, 59);
        private readonly Color _clrTextMuted = Color.FromArgb(100, 116, 139);

        public Form1()
        {
            InitializeComponent();
            SetupCustomUI();
            BindEvents();
            LoadInitialModelState();
        }

        private void SetupCustomUI()
        {
            this.Text = "YMH219 — ML.NET Görüntü Sınıflandırma Stüdyosu";
            this.Size = new Size(1180, 770);
            this.MinimumSize = new Size(1000, 670);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = _clrBg;
            this.Font = new Font("Segoe UI", 9.5F);

            _toolTip.AutoPopDelay = 5000;
            _toolTip.InitialDelay = 300;

            // Alt Durum Çubuğu
            Panel pnlStatus = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                BackColor = Color.FromArgb(226, 232, 240),
                Padding = new Padding(16, 8, 16, 8)
            };

            lblStatus = new Label
            {
                Text = "● Hazır",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = _clrPrimary
            };
            pnlStatus.Controls.Add(lblStatus);

            // Ana 2 Sütunlu Tablo (%56 Sol Görüntü & Tahmin, %44 Sağ Eğitim & Olasılıklar)
            TableLayoutPanel mainGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(12)
            };
            mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56F));
            mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
            mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            // ==================== SOL PANEL (GÖRÜNTÜ ÖNİZLEME VE TAHMİN) ====================
            Panel pnlLeft = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = _clrCard,
                Margin = new Padding(0, 0, 6, 0),
                Padding = new Padding(14)
            };

            Label lblLeftTitle = new Label
            {
                Text = "🖼️ Seçilen Görüntü ve Tahmin Sonucu",
                Dock = DockStyle.Top,
                Height = 32,
                Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
                ForeColor = _clrTextDark
            };

            // Ana Tahmin Sonuç Rozeti
            lblTopPrediction = new Label
            {
                Text = "Tahmin Bekleniyor — Model eğittikten sonra bir görüntü seçin",
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = _clrTextDark,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Margin = new Padding(0, 4, 0, 8)
            };

            // Alt İşlem Butonları
            FlowLayoutPanel flpLeftActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 10, 0, 0)
            };

            btnSelectImage = CreateActionButton("🔍 Görüntü Seç", 136, _clrPrimary, Color.White,
                "Tek bir görüntü dosyası (.jpg, .png, .bmp) seçerek kategori tahmini alır");

            btnBatchFolder = CreateActionButton("📂 Klasörü Toplu Tahmin Et", 188, _clrPurple, Color.White,
                "Seçilen klasördeki tüm görüntüleri toplu olarak sınıflandırır");

            btnExportResults = CreateActionButton("💾 Sonuçları Kaydet", 148, _clrSuccess, Color.White,
                "Tahmin geçmişini .csv veya .txt raporu olarak bilgisayara kaydeder");

            btnClearHistory = CreateActionButton("🧹 Temizle", 94, Color.FromArgb(100, 116, 139), Color.White,
                "Tahmin geçmişi listesini temizler");

            flpLeftActions.Controls.AddRange(new Control[]
            {
                btnSelectImage, btnBatchFolder, btnExportResults, btnClearHistory
            });

            // PictureBox Çerçevesi
            Panel pnlPicFrame = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(2)
            };

            picPreview = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(15, 23, 42),
                SizeMode = PictureBoxSizeMode.Zoom
            };
            pnlPicFrame.Controls.Add(picPreview);

            pnlLeft.Controls.Add(pnlPicFrame);
            pnlLeft.Controls.Add(flpLeftActions);
            pnlLeft.Controls.Add(lblTopPrediction);
            pnlLeft.Controls.Add(lblLeftTitle);

            // ==================== SAĞ PANEL (MODEL EĞİTİMİ VE OLASILIK DAĞILIMI) ====================
            Panel pnlRight = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = _clrCard,
                Margin = new Padding(6, 0, 0, 0),
                Padding = new Padding(14)
            };

            // 1) Üst Bölüm: ML.NET Model Eğitimi
            Panel pnlModelSection = new Panel
            {
                Dock = DockStyle.Top,
                Height = 142
            };

            Label lblModelHeader = new Label
            {
                Text = "🧠 ML.NET Model Eğitimi ve Veri Seti",
                Dock = DockStyle.Top,
                Height = 30,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = _clrTextDark
            };

            lblModelStatus = new Label
            {
                Text = "Model durumu kontrol ediliyor...",
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Color.FromArgb(254, 249, 195),
                ForeColor = _clrTextDark,
                Padding = new Padding(8, 4, 8, 4),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };

            FlowLayoutPanel flpTrainActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 46,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 8, 0, 0)
            };

            btnTrainDataset = CreateActionButton("⚙️ Veri Seti Klasöründen Eğit", 210, _clrAmber, Color.White,
                "İçinde kategori alt klasörleri (örn: Kedi, Kopek, Kus) bulunan ana klasörü seçip modeli eğitir");

            btnOpenSampleDir = CreateActionButton("📁 Örnek Veri Klasörü", 160, Color.FromArgb(71, 85, 105), Color.White,
                "Varsayılan SampleDataset klasörünü Dosya Gezgini'nde açar");

            flpTrainActions.Controls.AddRange(new Control[] { btnTrainDataset, btnOpenSampleDir });

            pnlModelSection.Controls.Add(flpTrainActions);
            pnlModelSection.Controls.Add(lblModelStatus);
            pnlModelSection.Controls.Add(lblModelHeader);

            // 2) Orta Bölüm: Tüm Sınıfların Güven Skorları (Olasılık Barları)
            Panel pnlScoresSection = new Panel
            {
                Dock = DockStyle.Top,
                Height = 225,
                Padding = new Padding(0, 6, 0, 6)
            };

            Label lblScoresHeader = new Label
            {
                Text = "📊 Tüm Sınıfların Güven Skorları (Olasılık Dağılımı)",
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = _clrTextDark
            };

            lstAllClassScores = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 42,
                BackColor = Color.FromArgb(248, 250, 252)
            };
            lstAllClassScores.DrawItem += LstAllClassScores_DrawItem;

            pnlScoresSection.Controls.Add(lstAllClassScores);
            pnlScoresSection.Controls.Add(lblScoresHeader);

            // 3) Alt Bölüm: Tahmin Geçmişi (Tekil ve Toplu Sonuçlar)
            Panel pnlHistorySection = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 6, 0, 0)
            };

            Label lblHistoryHeader = new Label
            {
                Text = "📋 Tahmin Geçmişi (Detay için satıra tıklayın)",
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = _clrTextDark
            };

            lstPredictionHistory = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 42,
                BackColor = Color.FromArgb(248, 250, 252)
            };
            lstPredictionHistory.DrawItem += LstPredictionHistory_DrawItem;

            pnlHistorySection.Controls.Add(lstPredictionHistory);
            pnlHistorySection.Controls.Add(lblHistoryHeader);

            pnlRight.Controls.Add(pnlHistorySection);
            pnlRight.Controls.Add(pnlScoresSection);
            pnlRight.Controls.Add(pnlModelSection);

            mainGrid.Controls.Add(pnlLeft, 0, 0);
            mainGrid.Controls.Add(pnlRight, 1, 0);

            this.Controls.Add(mainGrid);
            this.Controls.Add(pnlStatus);
        }

        private Button CreateActionButton(string text, int width, Color backColor, Color foreColor, string tooltipText)
        {
            var btn = new Button
            {
                Text = text,
                Size = new Size(width, 36),
                Margin = new Padding(0, 0, 6, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = foreColor,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                FlatAppearance = { BorderSize = 0 }
            };
            _toolTip.SetToolTip(btn, tooltipText);
            return btn;
        }

        // ==================== ÖZEL ÇİZİM: SINIF OLASILIK BARLARI ====================
        private void LstAllClassScores_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstAllClassScores.Items.Count) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (SolidBrush bg = new SolidBrush(Color.FromArgb(248, 250, 252)))
            {
                g.FillRectangle(bg, e.Bounds);
            }

            if (lstAllClassScores.Items[e.Index] is ClassScoreItem item)
            {
                bool isTop = e.Index == 0;
                Rectangle card = new Rectangle(e.Bounds.Left + 4, e.Bounds.Top + 3, e.Bounds.Width - 8, e.Bounds.Height - 6);

                using (SolidBrush cardBrush = new SolidBrush(Color.White))
                using (Pen borderPen = new Pen(isTop ? _clrSuccess : Color.FromArgb(203, 213, 225), isTop ? 1.5f : 1f))
                {
                    g.FillRectangle(cardBrush, card);
                    g.DrawRectangle(borderPen, card);
                }

                // Kategori Adı ve Yüzde
                string title = isTop ? $"🏆 {item.Category}" : item.Category;
                string pct = $"%{item.ConfidencePercent:F1}";
                Font fnt = new Font("Segoe UI", 9F, isTop ? FontStyle.Bold : FontStyle.Regular);

                TextRenderer.DrawText(g, title, fnt, new Rectangle(card.Left + 8, card.Top + 3, 180, 18), _clrTextDark,
                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, pct, new Font("Segoe UI", 9F, FontStyle.Bold),
                    new Rectangle(card.Right - 70, card.Top + 3, 62, 18),
                    isTop ? _clrSuccess : _clrTextMuted, TextFormatFlags.Right);

                // İlerleme Çubuğu (Progress Bar)
                Rectangle barBg = new Rectangle(card.Left + 8, card.Bottom - 11, card.Width - 16, 6);
                int fillWidth = (int)(barBg.Width * (item.ConfidencePercent / 100f));
                Rectangle barFill = new Rectangle(barBg.X, barBg.Y, Math.Max(2, fillWidth), barBg.Height);

                using (SolidBrush trackBrush = new SolidBrush(Color.FromArgb(226, 232, 240)))
                using (SolidBrush fillBrush = new SolidBrush(isTop ? _clrSuccess : _clrPrimary))
                {
                    g.FillRectangle(trackBrush, barBg);
                    g.FillRectangle(fillBrush, barFill);
                }
            }
        }

        // ==================== ÖZEL ÇİZİM: TAHMİN GEÇMİŞİ ====================
        private void LstPredictionHistory_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstPredictionHistory.Items.Count) return;

            Graphics g = e.Graphics;
            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            using (SolidBrush bg = new SolidBrush(Color.FromArgb(248, 250, 252)))
            {
                g.FillRectangle(bg, e.Bounds);
            }

            if (lstPredictionHistory.Items[e.Index] is ClassificationResult res)
            {
                Rectangle card = new Rectangle(e.Bounds.Left + 4, e.Bounds.Top + 2, e.Bounds.Width - 8, e.Bounds.Height - 4);
                using (SolidBrush cardBg = new SolidBrush(isSelected ? Color.FromArgb(219, 234, 254) : Color.White))
                using (Pen border = new Pen(isSelected ? _clrPrimary : Color.FromArgb(203, 213, 225)))
                {
                    g.FillRectangle(cardBg, card);
                    g.DrawRectangle(border, card);
                }

                string badge = $"{res.PredictedCategory} (%{res.TopConfidencePercent:F1})";
                Font badgeFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                SizeF sz = g.MeasureString(badge, badgeFont);
                Rectangle badgeRect = new Rectangle(card.Right - (int)sz.Width - 18, card.Top + 7, (int)sz.Width + 12, 22);

                using (SolidBrush bBg = new SolidBrush(Color.FromArgb(220, 252, 231)))
                using (SolidBrush bFg = new SolidBrush(Color.FromArgb(21, 128, 61)))
                {
                    g.FillRectangle(bBg, badgeRect);
                    g.DrawString(badge, badgeFont, bFg, badgeRect.X + 6, badgeRect.Y + 3);
                }

                Rectangle nameRect = new Rectangle(card.Left + 8, card.Top + 8, badgeRect.Left - card.Left - 12, 20);
                TextRenderer.DrawText(g, res.FileName, new Font("Segoe UI", 9F, FontStyle.Bold), nameRect, _clrTextDark,
                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private void LoadInitialModelState()
        {
            var res = _classifierService.TryLoadSavedModel();
            if (res.Success)
            {
                lblModelStatus.Text = $"✅ {res.Message}";
                lblModelStatus.BackColor = Color.FromArgb(220, 252, 231);
                UpdateStatus(res.Message, true);
            }
            else
            {
                lblModelStatus.Text = $"⚠️ {res.Message}";
                lblModelStatus.BackColor = Color.FromArgb(254, 249, 195);
                UpdateStatus("Model eğitimi bekleniyor.", true);
            }
        }

        private void BindEvents()
        {
            // Veri Seti Klasöründen Model Eğit
            btnTrainDataset.Click += (s, e) =>
            {
                using FolderBrowserDialog fbd = new FolderBrowserDialog
                {
                    Description = "İçinde kategori alt klasörleri (en az 2 kategori) bulunan veri seti ana klasörünü seçin:",
                    SelectedPath = _classifierService.DefaultDatasetDirectory
                };

                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    UpdateStatus("ML.NET modeli eğitiliyor, lütfen bekleyin...", true);
                    Application.DoEvents();

                    var result = _classifierService.TrainFromDirectory(fbd.SelectedPath);
                    if (result.Success)
                    {
                        string distSummary = string.Join(", ", result.CategoryCounts.Select(kv => $"{kv.Key}: {kv.Value}"));
                        lblModelStatus.Text = $"✅ {result.Message}\nDağılım: {distSummary}";
                        lblModelStatus.BackColor = Color.FromArgb(220, 252, 231);
                        UpdateStatus(result.Message, true);
                        MessageBox.Show($"{result.Message}\n\nKategori Dağılımı:\n{distSummary}",
                            "Eğitim Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        lblModelStatus.Text = $"❌ Eğitim başarısız: {result.Message}";
                        lblModelStatus.BackColor = Color.FromArgb(254, 226, 226);
                        UpdateStatus("Model eğitimi başarısız.", false);
                        MessageBox.Show(result.Message, "Eğitim Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            };

            // Örnek Veri Klasörünü Aç
            btnOpenSampleDir.Click += (s, e) =>
            {
                try
                {
                    Directory.CreateDirectory(_classifierService.DefaultDatasetDirectory);
                    System.Diagnostics.Process.Start("explorer.exe", _classifierService.DefaultDatasetDirectory);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Klasör açılamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            // Tek Görüntü Seç & Tahmin Et
            btnSelectImage.Click += (s, e) =>
            {
                if (!_classifierService.IsModelReady)
                {
                    MessageBox.Show("Tahmin almadan önce sağ üstteki 'Veri Seti Klasöründen Eğit' butonunu kullanarak en az 2 kategorili bir model eğitin.",
                        "Model Hazır Değil", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using OpenFileDialog ofd = new OpenFileDialog
                {
                    Title = "Sınıflandırılacak Görüntüyü Seçin",
                    Filter = "Görüntü Dosyaları (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
                };

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var result = _classifierService.PredictSingle(ofd.FileName);
                        _predictionHistory.Insert(0, result);
                        RefreshHistoryList();
                        DisplayClassificationResult(result);
                        UpdateStatus($"Tahmin tamamlandı: {result.SummaryText}", true);
                    }
                    catch (Exception ex)
                    {
                        UpdateStatus($"Tahmin hatası: {ex.Message}", false);
                        MessageBox.Show($"Görüntü sınıflandırılırken hata oluştu:\n{ex.Message}",
                            "Tahmin Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            };

            // Klasördeki Tüm Görüntüleri Toplu Tahmin Et
            btnBatchFolder.Click += (s, e) =>
            {
                if (!_classifierService.IsModelReady)
                {
                    MessageBox.Show("Toplu tahmin için önce modeli eğitin.", "Model Hazır Değil", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using FolderBrowserDialog fbd = new FolderBrowserDialog
                {
                    Description = "Toplu olarak sınıflandırılacak görüntülerin bulunduğu klasörü seçin:"
                };

                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var batchResults = _classifierService.PredictBatchFolder(fbd.SelectedPath);
                        for (int i = batchResults.Count - 1; i >= 0; i--)
                        {
                            _predictionHistory.Insert(0, batchResults[i]);
                        }

                        RefreshHistoryList();
                        if (batchResults.Count > 0)
                        {
                            DisplayClassificationResult(batchResults[0]);
                        }

                        UpdateStatus($"Toplu tahmin tamamlandı: {batchResults.Count} görüntü sınıflandırıldı.", true);
                        MessageBox.Show($"Seçilen klasördeki {batchResults.Count} adet görüntü başarıyla sınıflandırıldı.",
                            "Toplu Tahmin Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        UpdateStatus($"Toplu tahmin hatası: {ex.Message}", false);
                        MessageBox.Show(ex.Message, "Toplu Tahmin Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            };

            // Sonuçları Dosyaya Kaydet (.csv / .txt)
            btnExportResults.Click += (s, e) =>
            {
                if (_predictionHistory.Count == 0)
                {
                    MessageBox.Show("Dışa aktarılacak tahmin sonucu bulunmuyor.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using SaveFileDialog sfd = new SaveFileDialog
                {
                    Title = "Tahmin Sonuçlarını Kaydet",
                    Filter = "CSV Tablosu (*.csv)|*.csv|Metin Raporu (*.txt)|*.txt",
                    FileName = $"MLNET_Tahmin_Sonuclari_{DateTime.Now:yyyyMMdd_HHmm}"
                };

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        _classifierService.ExportResults(_predictionHistory, sfd.FileName);
                        UpdateStatus("Tahmin sonuçları dosyaya kaydedildi.", true);
                        MessageBox.Show("Tahmin sonuçları başarıyla kaydedildi.", "Kayıt Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Dosya kaydetme hatası:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            };

            // Geçmişi Temizle
            btnClearHistory.Click += (s, e) =>
            {
                _predictionHistory.Clear();
                RefreshHistoryList();
                lstAllClassScores.Items.Clear();
                var old = picPreview.Image;
                picPreview.Image = null;
                old?.Dispose();
                lblTopPrediction.Text = "Tahmin Bekleniyor — Yeni bir görüntü seçin";
                lblTopPrediction.BackColor = Color.FromArgb(241, 245, 249);
                lblTopPrediction.ForeColor = _clrTextDark;
                UpdateStatus("Tahmin geçmişi temizlendi.", true);
            };

            // Geçmişten Satır Seçince Önizlemeyi Güncelle
            lstPredictionHistory.SelectedIndexChanged += (s, e) =>
            {
                if (lstPredictionHistory.SelectedItem is ClassificationResult selected)
                {
                    DisplayClassificationResult(selected);
                }
            };

            this.FormClosing += (s, e) =>
            {
                picPreview.Image?.Dispose();
                _classifierService.Dispose();
            };
        }

        private void DisplayClassificationResult(ClassificationResult result)
        {
            if (File.Exists(result.FilePath))
            {
                try
                {
                    using FileStream fs = new FileStream(result.FilePath, FileMode.Open, FileAccess.Read);
                    Image loaded = Image.FromStream(fs);
                    var old = picPreview.Image;
                    picPreview.Image = new Bitmap(loaded);
                    old?.Dispose();
                }
                catch { }
            }

            lblTopPrediction.Text = $"🎯 Tahmin: {result.PredictedCategory.ToUpperInvariant()}   •   Güven Skoru: %{result.TopConfidencePercent:F1}";
            lblTopPrediction.BackColor = Color.FromArgb(220, 252, 231);
            lblTopPrediction.ForeColor = Color.FromArgb(21, 128, 61);

            lstAllClassScores.Items.Clear();
            foreach (var sc in result.AllScores)
            {
                lstAllClassScores.Items.Add(sc);
            }
        }

        private void RefreshHistoryList()
        {
            lstPredictionHistory.Items.Clear();
            foreach (var item in _predictionHistory)
            {
                lstPredictionHistory.Items.Add(item);
            }
        }

        private void UpdateStatus(string text, bool isSuccess)
        {
            lblStatus.Text = $"● {text}";
            lblStatus.ForeColor = isSuccess ? _clrPrimary : _clrDanger;
        }
    }
}