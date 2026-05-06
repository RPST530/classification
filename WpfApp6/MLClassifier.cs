using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace WpfApp6
{
    /// <summary>
    /// Генератор синтетических данных для обучения ML модели
    /// </summary>
    public class SyntheticDataGenerator
    {
        private readonly KnowledgeBase _knowledgeBase;
        private readonly Random _random;

        public SyntheticDataGenerator(KnowledgeBase knowledgeBase, int seed = 42)
        {
            _knowledgeBase = knowledgeBase;
            _random = new Random(seed);
        }

        /// <summary>
        /// Генерирует синтетическую выборку на основе базы знаний
        /// </summary>
        public List<FlourSample> GenerateDataset(int samplesPerClass = 100, double noisePercent = 0.15)
        {
            var dataset = new List<FlourSample>();

            foreach (var grade in _knowledgeBase.Grades)
            {
                for (int i = 0; i < samplesPerClass; i++)
                {
                    var sample = GenerateSample(grade, noisePercent);
                    dataset.Add(sample);
                }
            }

            return dataset;
        }

        private FlourSample GenerateSample(FlourGrade grade, double noisePercent)
        {
            var features = new Dictionary<string, double>();
            var propertyNames = _knowledgeBase.Properties.Select(p => p.Name).ToList();

            foreach (var propName in propertyNames)
            {
                if (grade.PropertyRanges.TryGetValue(propName, out var range))
                {
                    double value = GenerateValueInRange(range, noisePercent);
                    features[propName] = value;
                }
                else
                {
                    var property = _knowledgeBase.Properties.First(p => p.Name == propName);
                    features[propName] = GenerateValueInRange(property.PossibleValues, noisePercent);
                }
            }

            return new FlourSample
            {
                Features = features,
                Label = grade.Name,
                PropertyNames = propertyNames
            };
        }

        private double GenerateValueInRange(PropertyValueRange range, double noisePercent)
        {
            // Генерируем значение в диапазоне с равномерным распределением
            double baseValue = range.Min + _random.NextDouble() * (range.Max - range.Min);

            // Добавляем шум - до 15% от ширины диапазона
            double rangeWidth = range.Max - range.Min;
            double noiseRange = rangeWidth * noisePercent;
            double noise = (_random.NextDouble() * 2 - 1) * noiseRange;

            double result = baseValue + noise;

            // Иногда (10% случаев) генерируем значение за пределами диапазона
            if (_random.NextDouble() < 0.1)
            {
                if (_random.NextDouble() < 0.5)
                    result = range.Min - _random.NextDouble() * rangeWidth * 0.2; // ниже минимума
                else
                    result = range.Max + _random.NextDouble() * rangeWidth * 0.2; // выше максимума
            }

            // Обрезаем значение по глобальным границам
            return Math.Max(range.Min - rangeWidth * 0.3, Math.Min(range.Max + rangeWidth * 0.3, result));
        }

        /// <summary>
        /// Разбивает выборку на обучающую и тестовую с сохранением пропорций классов
        /// </summary>
        public (List<FlourSample> train, List<FlourSample> test) StratifiedSplit(
            List<FlourSample> dataset, double trainRatio = 0.7)
        {
            var train = new List<FlourSample>();
            var test = new List<FlourSample>();

            var groupedByClass = dataset.GroupBy(s => s.Label);

            foreach (var group in groupedByClass)
            {
                var samples = group.ToList();
                int trainCount = (int)Math.Round(samples.Count * trainRatio);
                Shuffle(samples, _random);
                train.AddRange(samples.Take(trainCount));
                test.AddRange(samples.Skip(trainCount));
            }

            return (train, test);
        }

        private void Shuffle<T>(List<T> list, Random random)
        {
            int n = list.Count;
            while (n > 1)
            {
                n--;
                int k = random.Next(n + 1);
                T value = list[k];
                list[k] = list[n];
                list[n] = value;
            }
        }
    }

    /// <summary>
    /// Представление одного образца муки для ML
    /// </summary>
    public class FlourSample
    {
        public Dictionary<string, double> Features { get; set; }
        public string Label { get; set; }
        public List<string> PropertyNames { get; set; }

        public double[] GetFeatureArray(List<string> propertyOrder)
        {
            return propertyOrder.Select(p => Features.ContainsKey(p) ? Features[p] : 0.0).ToArray();
        }
    }

    /// <summary>
    /// Узел дерева решений
    /// </summary>
    public class DecisionTreeNode
    {
        public bool IsLeaf { get; set; }
        public int FeatureIndex { get; set; }
        public string FeatureName { get; set; }
        public double Threshold { get; set; }
        public string PredictedClass { get; set; }
        public Dictionary<string, double> ClassProbabilities { get; set; }
        public DecisionTreeNode LeftChild { get; set; }
        public DecisionTreeNode RightChild { get; set; }
    }

    /// <summary>
    /// Реализация дерева решений C4.5
    /// </summary>
    public class DecisionTreeC45
    {
        private DecisionTreeNode _root;
        private List<string> _featureNames;
        private int _maxDepth;
        private int _minSamplesSplit;
        private double _minGainRatio;

        public DecisionTreeC45(int maxDepth = 10, int minSamplesSplit = 5, double minGainRatio = 0.01)
        {
            _maxDepth = maxDepth;
            _minSamplesSplit = minSamplesSplit;
            _minGainRatio = minGainRatio;
        }

        public void Fit(List<FlourSample> samples)
        {
            if (samples == null || samples.Count == 0)
                throw new ArgumentException("Обучающая выборка пуста");

            _featureNames = samples[0].PropertyNames;
            var data = samples.Select(s => s.GetFeatureArray(_featureNames)).ToList();
            var labels = samples.Select(s => s.Label).ToList();

            _root = BuildTree(data, labels, 0);
        }

        private DecisionTreeNode BuildTree(List<double[]> data, List<string> labels, int depth)
        {
            int nSamples = data.Count;

            var classCounts = GetClassCounts(labels);

            if (classCounts.Count == 1 || nSamples < _minSamplesSplit || depth >= _maxDepth)
            {
                return CreateLeafNode(classCounts, nSamples);
            }

            var bestSplit = FindBestSplit(data, labels);

            if (bestSplit.GainRatio < _minGainRatio || bestSplit.FeatureIndex == -1)
            {
                return CreateLeafNode(classCounts, nSamples);
            }

            var leftIndices = new List<int>();
            var rightIndices = new List<int>();

            for (int i = 0; i < nSamples; i++)
            {
                if (data[i][bestSplit.FeatureIndex] <= bestSplit.Threshold)
                    leftIndices.Add(i);
                else
                    rightIndices.Add(i);
            }

            if (leftIndices.Count == 0 || rightIndices.Count == 0)
            {
                return CreateLeafNode(classCounts, nSamples);
            }

            var node = new DecisionTreeNode
            {
                IsLeaf = false,
                FeatureIndex = bestSplit.FeatureIndex,
                FeatureName = _featureNames[bestSplit.FeatureIndex],
                Threshold = bestSplit.Threshold,
                ClassProbabilities = CalculateProbabilities(classCounts, nSamples)
            };

            var leftData = leftIndices.Select(i => data[i]).ToList();
            var leftLabels = leftIndices.Select(i => labels[i]).ToList();
            node.LeftChild = BuildTree(leftData, leftLabels, depth + 1);

            var rightData = rightIndices.Select(i => data[i]).ToList();
            var rightLabels = rightIndices.Select(i => labels[i]).ToList();
            node.RightChild = BuildTree(rightData, rightLabels, depth + 1);

            return node;
        }

        private DecisionTreeNode CreateLeafNode(Dictionary<string, int> classCounts, int totalSamples)
        {
            return new DecisionTreeNode
            {
                IsLeaf = true,
                PredictedClass = classCounts.OrderByDescending(kv => kv.Value).First().Key,
                ClassProbabilities = CalculateProbabilities(classCounts, totalSamples)
            };
        }

        private Dictionary<string, double> CalculateProbabilities(Dictionary<string, int> classCounts, int totalSamples)
        {
            var probabilities = new Dictionary<string, double>();
            foreach (var kvp in classCounts)
            {
                probabilities[kvp.Key] = (double)kvp.Value / totalSamples;
            }
            return probabilities;
        }

        private (int FeatureIndex, double Threshold, double GainRatio) FindBestSplit(
            List<double[]> data, List<string> labels)
        {
            int nFeatures = _featureNames.Count;
            int bestFeature = -1;
            double bestThreshold = 0;
            double bestGainRatio = 0;
            double parentEntropy = CalculateEntropy(labels);

            for (int featureIdx = 0; featureIdx < nFeatures; featureIdx++)
            {
                var featureValues = data.Select(d => d[featureIdx]).Distinct().OrderBy(v => v).ToList();

                // Берем не все значения, а с шагом для ускорения
                int step = Math.Max(1, featureValues.Count / 20);
                for (int i = 0; i < featureValues.Count - 1; i += step)
                {
                    double threshold = (featureValues[i] + featureValues[Math.Min(i + 1, featureValues.Count - 1)]) / 2.0;

                    var leftLabels = new List<string>();
                    var rightLabels = new List<string>();

                    for (int j = 0; j < data.Count; j++)
                    {
                        if (data[j][featureIdx] <= threshold)
                            leftLabels.Add(labels[j]);
                        else
                            rightLabels.Add(labels[j]);
                    }

                    if (leftLabels.Count == 0 || rightLabels.Count == 0)
                        continue;

                    double infoGain = CalculateInformationGain(parentEntropy, leftLabels, rightLabels);
                    double splitInfo = CalculateSplitInformation(leftLabels.Count, rightLabels.Count, labels.Count);

                    double gainRatio = splitInfo > 0 ? infoGain / splitInfo : 0;

                    if (gainRatio > bestGainRatio)
                    {
                        bestGainRatio = gainRatio;
                        bestFeature = featureIdx;
                        bestThreshold = threshold;
                    }
                }
            }

            return (bestFeature, bestThreshold, bestGainRatio);
        }

        private double CalculateEntropy(List<string> labels)
        {
            var counts = GetClassCounts(labels);
            double total = labels.Count;
            double entropy = 0;

            foreach (var count in counts.Values)
            {
                double probability = count / total;
                if (probability > 0)
                    entropy -= probability * Math.Log(probability, 2);
            }

            return entropy;
        }

        private double CalculateInformationGain(double parentEntropy, List<string> leftLabels, List<string> rightLabels)
        {
            double totalSamples = leftLabels.Count + rightLabels.Count;
            double leftEntropy = CalculateEntropy(leftLabels);
            double rightEntropy = CalculateEntropy(rightLabels);

            double weightedEntropy = (leftLabels.Count / totalSamples) * leftEntropy +
                                    (rightLabels.Count / totalSamples) * rightEntropy;

            return parentEntropy - weightedEntropy;
        }

        private double CalculateSplitInformation(int leftCount, int rightCount, int totalCount)
        {
            double leftRatio = (double)leftCount / totalCount;
            double rightRatio = (double)rightCount / totalCount;
            double splitInfo = 0;

            if (leftRatio > 0)
                splitInfo -= leftRatio * Math.Log(leftRatio, 2);
            if (rightRatio > 0)
                splitInfo -= rightRatio * Math.Log(rightRatio, 2);

            return splitInfo;
        }

        private Dictionary<string, int> GetClassCounts(List<string> labels)
        {
            var counts = new Dictionary<string, int>();
            foreach (var label in labels)
            {
                if (counts.ContainsKey(label))
                    counts[label]++;
                else
                    counts[label] = 1;
            }
            return counts;
        }

        /// <summary>
        /// Предсказывает класс для образца с возможными пропущенными признаками
        /// </summary>
        public string Predict(Dictionary<string, double> features, List<string> propertyOrder)
        {
            if (_root == null)
                throw new InvalidOperationException("Модель не обучена");

            double[] featureArray = new double[propertyOrder.Count];
            for (int i = 0; i < propertyOrder.Count; i++)
            {
                featureArray[i] = features.ContainsKey(propertyOrder[i]) ? features[propertyOrder[i]] : 0.0;
            }

            return PredictNode(_root, featureArray, features);
        }

        private string PredictNode(DecisionTreeNode node, double[] featureArray, Dictionary<string, double> originalFeatures)
        {
            if (node.IsLeaf)
                return node.PredictedClass;

            // Если признак отсутствует в исходных данных, идем в оба поддерева и выбираем наиболее вероятный класс
            if (!originalFeatures.ContainsKey(node.FeatureName))
            {
                var leftResult = node.LeftChild != null ? PredictNode(node.LeftChild, featureArray, originalFeatures) : null;
                var rightResult = node.RightChild != null ? PredictNode(node.RightChild, featureArray, originalFeatures) : null;

                // Возвращаем наиболее вероятный класс из текущего узла
                if (node.ClassProbabilities != null && node.ClassProbabilities.Any())
                    return node.ClassProbabilities.OrderByDescending(kv => kv.Value).First().Key;

                return leftResult ?? rightResult ?? "Неизвестно";
            }

            if (featureArray[node.FeatureIndex] <= node.Threshold)
            {
                if (node.LeftChild == null)
                    return node.ClassProbabilities?.OrderByDescending(kv => kv.Value).First().Key ?? "Неизвестно";
                return PredictNode(node.LeftChild, featureArray, originalFeatures);
            }
            else
            {
                if (node.RightChild == null)
                    return node.ClassProbabilities?.OrderByDescending(kv => kv.Value).First().Key ?? "Неизвестно";
                return PredictNode(node.RightChild, featureArray, originalFeatures);
            }
        }
    }

    /// <summary>
    /// Метрики качества классификации
    /// </summary>
    public class ClassificationMetrics
    {
        public double Accuracy { get; set; }
        public Dictionary<string, ClassMetrics> PerClassMetrics { get; set; } = new Dictionary<string, ClassMetrics>();
        public double MacroAvgPrecision { get; set; }
        public double MacroAvgRecall { get; set; }
        public double MacroAvgF1 { get; set; }
        public double WeightedAvgPrecision { get; set; }
        public double WeightedAvgRecall { get; set; }
        public double WeightedAvgF1 { get; set; }

        public string GetReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Точность на тестовой выборке (accuracy) = {Accuracy:P1}");
            sb.AppendLine();
            sb.AppendLine("Отчет по классам (classification_report):");
            sb.AppendLine($"{"Класс",-35} {"Precision",-10} {"Recall",-10} {"F1-score",-10} {"Support",-10}");

            foreach (var kvp in PerClassMetrics)
            {
                var m = kvp.Value;
                sb.AppendLine($"{kvp.Key,-35} {m.Precision,-10:F2} {m.Recall,-10:F2} {m.F1Score,-10:F2} {m.Support,-10}");
            }

            sb.AppendLine();
            sb.AppendLine($"Macro avg (Precision): {MacroAvgPrecision:F2}");
            sb.AppendLine($"Macro avg (Recall): {MacroAvgRecall:F2}");
            sb.AppendLine($"Macro avg (F1-score): {MacroAvgF1:F2}");
            sb.AppendLine();
            sb.AppendLine($"Weighted avg (Precision): {WeightedAvgPrecision:F2}");
            sb.AppendLine($"Weighted avg (Recall): {WeightedAvgRecall:F2}");
            sb.AppendLine($"Weighted avg (F1-score): {WeightedAvgF1:F2}");

            return sb.ToString();
        }
    }

    public class ClassMetrics
    {
        public double Precision { get; set; }
        public double Recall { get; set; }
        public double F1Score { get; set; }
        public int Support { get; set; }
    }

    /// <summary>
    /// Основной класс ML классификатора
    /// </summary>
    public class MLFlourClassifier
    {
        private DecisionTreeC45 _tree;
        private List<string> _propertyOrder;
        private bool _isTrained = false;
        private ClassificationMetrics _metrics;
        private readonly KnowledgeBase _knowledgeBase;

        public bool IsTrained => _isTrained;
        public ClassificationMetrics Metrics => _metrics;

        public MLFlourClassifier(KnowledgeBase knowledgeBase)
        {
            _knowledgeBase = knowledgeBase;
        }

        /// <summary>
        /// Обучает модель на синтетических данных с перекрестной проверкой
        /// </summary>
        public ClassificationMetrics Train(int samplesPerClass = 100, int seed = 42)
        {
            var generator = new SyntheticDataGenerator(_knowledgeBase, seed);
            var dataset = generator.GenerateDataset(samplesPerClass, 0.15); // 15% шума для реалистичности
            var (trainSet, testSet) = generator.StratifiedSplit(dataset, 0.7);

            _propertyOrder = _knowledgeBase.Properties.Select(p => p.Name).ToList();
            _tree = new DecisionTreeC45(maxDepth: 8, minSamplesSplit: 10, minGainRatio: 0.05);
            _tree.Fit(trainSet);
            _isTrained = true;

            _metrics = EvaluateModel(testSet);
            return _metrics;
        }

        /// <summary>
        /// Предсказывает класс для входных данных (поддерживает неполные данные)
        /// </summary>
        public string Predict(Dictionary<string, double> features)
        {
            if (!_isTrained)
                throw new InvalidOperationException("Модель не обучена. Нажмите 'Обучить ML модель'.");

            // Дополняем отсутствующие признаки средними значениями из базы знаний
            var completeFeatures = new Dictionary<string, double>(features);
            foreach (var propName in _propertyOrder)
            {
                if (!completeFeatures.ContainsKey(propName))
                {
                    // Используем среднее значение глобального диапазона
                    var prop = _knowledgeBase.Properties.First(p => p.Name == propName);
                    if (prop != null)
                    {
                        completeFeatures[propName] = (prop.PossibleValues.Min + prop.PossibleValues.Max) / 2.0;
                    }
                }
            }

            return _tree.Predict(completeFeatures, _propertyOrder);
        }

        private ClassificationMetrics EvaluateModel(List<FlourSample> testSet)
        {
            var metrics = new ClassificationMetrics();
            var allClasses = _knowledgeBase.Grades.Select(g => g.Name).ToList();
            var classCounts = new Dictionary<string, int>();
            var truePositives = new Dictionary<string, int>();
            var falsePositives = new Dictionary<string, int>();
            var falseNegatives = new Dictionary<string, int>();

            foreach (var className in allClasses)
            {
                classCounts[className] = 0;
                truePositives[className] = 0;
                falsePositives[className] = 0;
                falseNegatives[className] = 0;
            }

            int correctPredictions = 0;

            foreach (var sample in testSet)
            {
                string predicted = _tree.Predict(sample.Features, _propertyOrder);
                string actual = sample.Label;

                classCounts[actual]++;

                if (predicted == actual)
                {
                    correctPredictions++;
                    truePositives[actual]++;
                }
                else
                {
                    falsePositives[predicted]++;
                    falseNegatives[actual]++;
                }
            }

            metrics.Accuracy = (double)correctPredictions / testSet.Count;

            double totalPrecision = 0;
            double totalRecall = 0;
            double totalF1 = 0;
            double weightedPrecisionSum = 0;
            double weightedRecallSum = 0;
            double weightedF1Sum = 0;
            int classCount = allClasses.Count;

            foreach (var className in allClasses)
            {
                int tp = truePositives[className];
                int fp = falsePositives[className];
                int fn = falseNegatives[className];
                int support = classCounts[className];

                double precision = tp + fp > 0 ? (double)tp / (tp + fp) : 0;
                double recall = tp + fn > 0 ? (double)tp / (tp + fn) : 0;
                double f1 = precision + recall > 0 ? 2 * precision * recall / (precision + recall) : 0;

                metrics.PerClassMetrics[className] = new ClassMetrics
                {
                    Precision = precision,
                    Recall = recall,
                    F1Score = f1,
                    Support = support
                };

                totalPrecision += precision;
                totalRecall += recall;
                totalF1 += f1;

                double weight = (double)support / testSet.Count;
                weightedPrecisionSum += precision * weight;
                weightedRecallSum += recall * weight;
                weightedF1Sum += f1 * weight;
            }

            metrics.MacroAvgPrecision = totalPrecision / classCount;
            metrics.MacroAvgRecall = totalRecall / classCount;
            metrics.MacroAvgF1 = totalF1 / classCount;
            metrics.WeightedAvgPrecision = weightedPrecisionSum;
            metrics.WeightedAvgRecall = weightedRecallSum;
            metrics.WeightedAvgF1 = weightedF1Sum;

            return metrics;
        }
    }
}