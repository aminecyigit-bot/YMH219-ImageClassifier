using System;
using System.Collections.Generic;
using System.Linq;

namespace YMH219_ImageClassifier.Models
{
    public class ClassScoreItem
    {
        public string Category { get; set; } = string.Empty;
        public float ConfidencePercent { get; set; }
    }

    public class ClassificationResult
    {
        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string PredictedCategory { get; set; } = string.Empty;
        public float TopConfidencePercent { get; set; }
        public List<ClassScoreItem> AllScores { get; set; } = new();
        public DateTime PredictedAt { get; set; } = DateTime.Now;

        public string SummaryText =>
            $"{FileName} -> {PredictedCategory} (%{TopConfidencePercent:F1})";
    }
}