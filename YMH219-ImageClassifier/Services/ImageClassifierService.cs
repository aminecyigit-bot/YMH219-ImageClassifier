using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms.Image;
using YMH219_ImageClassifier.Models;

namespace YMH219_ImageClassifier.Services
{
    public class ImageClassifierService : IDisposable
    {
        private readonly MLContext _mlContext;
        private ITransformer? _trainedModel;
        private PredictionEngine<ImageData, ImagePrediction>? _predictionEngine;
        private List<string> _orderedLabels = new();

        private readonly string _modelPath;
        private readonly string _labelsMetaPath;
        private readonly string _defaultDatasetDir;

        private static readonly string[] SupportedExtensions = { ".jpg", ".jpeg", ".png", ".bmp" };

        public bool IsModelReady => _trainedModel != null && _predictionEngine != null;
        public IReadOnlyList<string> Categories => _orderedLabels.AsReadOnly();
        public string DefaultDatasetDirectory => _defaultDatasetDir;
        public string ModelFilePath => _modelPath;

        public ImageClassifierService()
        {
            _mlContext = new MLContext(seed: 42);
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _modelPath = Path.Combine(baseDir, "image_classifier_model.zip");
            _labelsMetaPath = Path.Combine(baseDir, "image_classifier_labels.txt");
            _defaultDatasetDir = Path.Combine(baseDir, "SampleDataset");

            Directory.CreateDirectory(_defaultDatasetDir);
        }

        /// <summary>
        /// Daha önce eğitilip diske kaydedilmiş ML.NET modelini (.zip) yükler.
        /// </summary>
        public (bool Success, string Message) TryLoadSavedModel()
        {
            try
            {
                if (!File.Exists(_modelPath))
                {
                    return (false, "Henüz kayıtlı bir ML.NET modeli bulunamadı. Lütfen bir veri seti klasörü seçip modeli eğitin.");
                }

                _trainedModel = _mlContext.Model.Load(_modelPath, out _);
                _predictionEngine?.Dispose();
                _predictionEngine = _mlContext.Model.CreatePredictionEngine<ImageData, ImagePrediction>(_trainedModel);

                if (File.Exists(_labelsMetaPath))
                {
                    _orderedLabels = File.ReadAllLines(_labelsMetaPath, Encoding.UTF8)
                        .Where(l => !string.IsNullOrWhiteSpace(l))
                        .ToList();
                }

                return (true, $"Kayıtlı ML.NET modeli yüklendi ({_orderedLabels.Count} kategori: {string.Join(", ", _orderedLabels)}).");
            }
            catch (Exception ex)
            {
                _trainedModel = null;
                _predictionEngine = null;
                return (false, $"Kayıtlı model yüklenirken hata oluştu: {ex.Message}");
            }
        }

        /// <summary>
        /// Alt klasörleri kategori etiketi olan bir veri seti dizininden ML.NET modelini eğitir ve diske kaydeder.
        /// </summary>
        public (bool Success, string Message, Dictionary<string, int> CategoryCounts) TrainFromDirectory(string datasetRootFolder)
        {
            var counts = new Dictionary<string, int>();

            try
            {
                if (string.IsNullOrWhiteSpace(datasetRootFolder) || !Directory.Exists(datasetRootFolder))
                {
                    return (false, "Seçilen veri seti klasörü bulunamadı.", counts);
                }

                var subDirs = Directory.GetDirectories(datasetRootFolder);
                var trainingList = new List<ImageData>();

                foreach (var dir in subDirs)
                {
                    string categoryName = Path.GetFileName(dir);
                    var files = Directory.GetFiles(dir)
                        .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                        .ToList();

                    if (files.Count == 0) continue;

                    counts[categoryName] = files.Count;
                    foreach (var file in files)
                    {
                        trainingList.Add(new ImageData
                        {
                            ImagePath = file,
                            Label = categoryName
                        });
                    }
                }

                if (counts.Count < 2)
                {
                    return (false,
                        $"Model eğitimi için en az 2 farklı kategori klasörü gereklidir (Bulunan: {counts.Count}).\nKlasör içinde her kategori için ayrı bir alt klasör (örn: Kedi, Kopek, Kus) oluşturun.",
                        counts);
                }

                if (trainingList.Count < 4)
                {
                    return (false, "Sağlıklı bir eğitim için toplam en az 4 etiketli görüntü bulunmalıdır.", counts);
                }

                IDataView dataView = _mlContext.Data.LoadFromEnumerable(trainingList);

                // ML.NET Görüntü İşleme ve Çok Sınıflı Sınıflandırma Hattı (Pipeline)
                var pipeline = _mlContext.Transforms.Conversion
                    .MapValueToKey(outputColumnName: "LabelKey", inputColumnName: nameof(ImageData.Label))
                    .Append(_mlContext.Transforms.LoadImages(
                        outputColumnName: "RawImage",
                        imageFolder: "",
                        inputColumnName: nameof(ImageData.ImagePath)))
                    .Append(_mlContext.Transforms.ResizeImages(
                        outputColumnName: "ResizedImage",
                        imageWidth: 64,
                        imageHeight: 64,
                        inputColumnName: "RawImage",
                        resizing: ImageResizingEstimator.ResizingKind.Fill))
                    .Append(_mlContext.Transforms.ExtractPixels(
                        outputColumnName: "Features",
                        inputColumnName: "ResizedImage",
                        colorsToExtract: ImagePixelExtractingEstimator.ColorBits.Rgb,
                        interleavePixelColors: true,
                        scaleImage: 1f / 255f))
                    .Append(_mlContext.MulticlassClassification.Trainers.LbfgsMaximumEntropy(
                        labelColumnName: "LabelKey",
                        featureColumnName: "Features"))
                    .Append(_mlContext.Transforms.Conversion.MapKeyToValue(
                        outputColumnName: "PredictedLabel",
                        inputColumnName: "PredictedLabel"));

                _trainedModel = pipeline.Fit(dataView);

                // Eğitim sırasındaki kategori anahtar (Key) sırasını oku
                var transformedData = _trainedModel.Transform(dataView);
                VBuffer<ReadOnlyMemory<char>> keyValues = default;
                transformedData.Schema["LabelKey"].GetKeyValues(ref keyValues);
                _orderedLabels = keyValues.DenseValues().Select(v => v.ToString()).ToList();

                // Eğitilen modeli ve etiket listesini diske kaydet
                _mlContext.Model.Save(_trainedModel, dataView.Schema, _modelPath);
                File.WriteAllLines(_labelsMetaPath, _orderedLabels, Encoding.UTF8);

                _predictionEngine?.Dispose();
                _predictionEngine = _mlContext.Model.CreatePredictionEngine<ImageData, ImagePrediction>(_trainedModel);

                return (true,
                    $"Model başarıyla eğitildi! ({counts.Count} kategori, toplam {trainingList.Count} görüntü)",
                    counts);
            }
            catch (Exception ex)
            {
                return (false, $"ML.NET eğitim hatası: {ex.Message}", counts);
            }
        }

        /// <summary>
        /// Tek bir görüntü dosyası için kategori tahmini ve tüm sınıfların olasılık dağılımını hesaplar.
        /// </summary>
        public ClassificationResult PredictSingle(string imageFilePath)
        {
            if (!IsModelReady || _predictionEngine == null)
                throw new InvalidOperationException("Henüz eğitilmiş veya yüklenmiş bir ML.NET modeli yok.");

            if (string.IsNullOrWhiteSpace(imageFilePath) || !File.Exists(imageFilePath))
                throw new FileNotFoundException("Tahmin edilecek görüntü dosyası bulunamadı.", imageFilePath);

            string ext = Path.GetExtension(imageFilePath).ToLowerInvariant();
            if (!SupportedExtensions.Contains(ext))
                throw new NotSupportedException($"Desteklenmeyen dosya uzantısı ({ext}). Lütfen .jpg, .png veya .bmp seçin.");

            var input = new ImageData { ImagePath = imageFilePath };
            ImagePrediction prediction = _predictionEngine.Predict(input);

            var allScores = new List<ClassScoreItem>();
            for (int i = 0; i < prediction.Score.Length; i++)
            {
                string catName = i < _orderedLabels.Count ? _orderedLabels[i] : $"Sınıf_{i + 1}";
                allScores.Add(new ClassScoreItem
                {
                    Category = catName,
                    ConfidencePercent = Math.Max(0f, Math.Min(100f, prediction.Score[i] * 100f))
                });
            }

            allScores = allScores.OrderByDescending(s => s.ConfidencePercent).ToList();
            var topItem = allScores.FirstOrDefault();

            return new ClassificationResult
            {
                FileName = Path.GetFileName(imageFilePath),
                FilePath = imageFilePath,
                PredictedCategory = topItem?.Category ?? prediction.PredictedLabel,
                TopConfidencePercent = topItem?.ConfidencePercent ?? 0f,
                AllScores = allScores,
                PredictedAt = DateTime.Now
            };
        }

        /// <summary>
        /// Bir klasördeki tüm desteklenen görüntüleri toplu olarak sınıflandırır.
        /// </summary>
        public List<ClassificationResult> PredictBatchFolder(string folderPath)
        {
            if (!IsModelReady)
                throw new InvalidOperationException("Toplu tahmin için önce bir model eğitin veya yükleyin.");

            if (!Directory.Exists(folderPath))
                throw new DirectoryNotFoundException("Seçilen klasör bulunamadı.");

            var imageFiles = Directory.GetFiles(folderPath)
                .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .ToList();

            if (imageFiles.Count == 0)
                throw new InvalidOperationException("Seçilen klasörde desteklenen formatta (.jpg, .png, .bmp) görüntü bulunamadı.");

            var results = new List<ClassificationResult>();
            foreach (var file in imageFiles)
            {
                results.Add(PredictSingle(file));
            }

            return results;
        }

        /// <summary>
        /// Tahmin sonuçlarını CSV veya TXT dosyası olarak diske kaydeder.
        /// </summary>
        public void ExportResults(IEnumerable<ClassificationResult> results, string outputPath)
        {
            using StreamWriter sw = new StreamWriter(outputPath, false, Encoding.UTF8);
            bool isCsv = Path.GetExtension(outputPath).Equals(".csv", StringComparison.OrdinalIgnoreCase);

            if (isCsv)
            {
                sw.WriteLine("DosyaAdi;TahminEdilenKategori;GuvenSkoruYuzde;TumSinifOlasiliklari;Tarih");
                foreach (var r in results)
                {
                    string detay = string.Join(" | ", r.AllScores.Select(s => $"{s.Category}: %{s.ConfidencePercent:F1}"));
                    sw.WriteLine($"{r.FileName};{r.PredictedCategory};%{r.TopConfidencePercent:F2};{detay};{r.PredictedAt:dd.MM.yyyy HH:mm:ss}");
                }
            }
            else
            {
                sw.WriteLine("YMH219 - ML.NET Görüntü Sınıflandırma Tahmin Raporu");
                sw.WriteLine($"Oluşturma Tarihi: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
                sw.WriteLine(new string('=', 65));

                foreach (var r in results)
                {
                    sw.WriteLine($"Dosya             : {r.FileName}");
                    sw.WriteLine($"Tahmin Kategorisi : {r.PredictedCategory} (%{r.TopConfidencePercent:F2})");
                    sw.WriteLine("Sınıf Dağılımı    : " + string.Join(", ", r.AllScores.Select(s => $"{s.Category} (%{s.ConfidencePercent:F1})")));
                    sw.WriteLine(new string('-', 65));
                }
            }
        }

        public void Dispose()
        {
            _predictionEngine?.Dispose();
        }
    }
}