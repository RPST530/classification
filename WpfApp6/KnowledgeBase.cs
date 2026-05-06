using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;

namespace WpfApp6
{
    // Диапазон значений свойства
    public class PropertyValueRange
    {
        public double Min { get; set; }
        public double Max { get; set; }

        public bool Contains(double value) => value >= Min && value <= Max;

        public override string ToString() => $"[{Min}, {Max}]";
    }

    // Сорт муки
    public class FlourGrade
    {
        public string Name { get; set; }
        public Dictionary<string, PropertyValueRange> PropertyRanges { get; set; } = new Dictionary<string, PropertyValueRange>();
    }

    // Свойство муки
    public class FlourProperty
    {
        public string Name { get; set; }
        public bool IsInteger { get; set; }
        public PropertyValueRange PossibleValues { get; set; }
    }

    // База знаний
    public class KnowledgeBase
    {
        public ObservableCollection<FlourGrade> Grades { get; } = new ObservableCollection<FlourGrade>();
        public ObservableCollection<FlourProperty> Properties { get; } = new ObservableCollection<FlourProperty>();

        public bool IsComplete()
        {
            if (Grades.Count == 0 || Properties.Count == 0) return false;
            foreach (var grade in Grades)
            {
                if (grade.PropertyRanges.Count == 0) return false;
                foreach (var prop in Properties)
                {
                    if (!grade.PropertyRanges.ContainsKey(prop.Name))
                        return false;
                }
            }
            return true;
        }

        public FlourGrade GetGrade(string name) => Grades.FirstOrDefault(g => g.Name == name);

        public (bool isValid, string message) ValidateCompleteness()
        {
            var errors = new List<string>();

            if (Properties.Count == 0)
            {
                errors.Add("Нет свойств.");
                return (false, string.Join("\n", errors));
            }

            if (Grades.Count == 0)
            {
                errors.Add("Нет сортов.");
                return (false, string.Join("\n", errors));
            }

            foreach (var grade in Grades)
            {
                if (grade.PropertyRanges.Count == 0)
                {
                    errors.Add($"У типа '{grade.Name}' нет свойств");
                    continue;
                }

                foreach (var prop in Properties)
                {
                    if (grade.PropertyRanges.ContainsKey(prop.Name))
                    {
                        var range = grade.PropertyRanges[prop.Name];

                        if (range.Min > range.Max)
                        {
                            errors.Add($"min > max");
                        }

                        if (range.Min < prop.PossibleValues.Min)
                        {
                            errors.Add($"min={range.Min} < глобального минимума {prop.PossibleValues.Min}");
                        }

                        if (range.Max > prop.PossibleValues.Max)
                        {
                            errors.Add($"max={range.Max} > глобального максимума {prop.PossibleValues.Max}");
                        }
                    }
                    else
                    {
                        errors.Add($"У сорта '{grade.Name}' отсутствует свойство '{prop.Name}'");
                    }
                }
            }

            if (errors.Any())
            {
                return (false, string.Join("\n", errors));
            }

            return (true, "ПРОВЕРКА ПРОЙДЕНА");
        }
    }

    // Результат классификации
    public class ClassificationResult
    {
        public List<FlourGrade> MatchingGrades { get; set; } = new List<FlourGrade>();
        public string Explanation { get; set; }
    }

    // Классификатор на основе правил
    public class FlourClassifier
    {
        private readonly KnowledgeBase _knowledgeBase;

        public FlourClassifier(KnowledgeBase knowledgeBase)
        {
            _knowledgeBase = knowledgeBase;
        }

        public ClassificationResult Classify(Dictionary<string, double> sampleValues)
        {
            var matching = new List<FlourGrade>();
            var explanationBuilder = new StringBuilder();

            foreach (var grade in _knowledgeBase.Grades)
            {
                bool matches = true;
                var mismatches = new List<string>();

                foreach (var prop in _knowledgeBase.Properties)
                {
                    if (sampleValues.TryGetValue(prop.Name, out double value))
                    {
                        if (grade.PropertyRanges.TryGetValue(prop.Name, out var range))
                        {
                            if (!range.Contains(value))
                            {
                                matches = false;
                                mismatches.Add($"Свойство '{prop.Name}' = {value} не входит в диапазон {range}");
                            }
                        }
                        else
                        {
                            matches = false;
                            mismatches.Add($"Свойство '{prop.Name}' не определено для сорта '{grade.Name}'");
                        }
                    }
                }

                if (matches)
                    matching.Add(grade);
                else
                {
                    explanationBuilder.AppendLine($"Сорт \"{grade.Name}\" исключён по причинам:");
                    foreach (var reason in mismatches)
                        explanationBuilder.AppendLine($"  - {reason}");
                    explanationBuilder.AppendLine();
                }
            }

            return new ClassificationResult
            {
                MatchingGrades = matching,
                Explanation = explanationBuilder.ToString()
            };
        }
    }
}