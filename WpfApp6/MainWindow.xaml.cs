using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp6
{
    public partial class MainWindow : Window
    {
        public KnowledgeBase KnowledgeBase { get; } = new KnowledgeBase();
        private MLFlourClassifier _mlClassifier;

        // Вспомогательный класс для чекбоксов свойств (описание свойств сорта)
        public class PropertySelection : INotifyPropertyChanged
        {
            public string Name { get; set; }
            private bool _isSelected;
            public bool IsSelected
            {
                get => _isSelected;
                set { _isSelected = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected))); }
            }
            public event PropertyChangedEventHandler PropertyChanged;
        }

        private ObservableCollection<PropertySelection> _propertySelections = new ObservableCollection<PropertySelection>();

        // Класс для ввода значений свойств
        public class PropertyValueEntry : INotifyPropertyChanged
        {
            public string Name { get; set; }
            private string _value;
            public string Value
            {
                get => _value;
                set { _value = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value))); }
            }
            public event PropertyChangedEventHandler PropertyChanged;
        }

        private ObservableCollection<PropertyValueEntry> _propertyValueEntries = new ObservableCollection<PropertyValueEntry>();

        public MainWindow()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            InitializeDefaultKnowledgeBase();
            RefreshAllEditorLists();
            RefreshPropertyInputItems();
            RefreshKnowledgeViewer();
            UpdateMLStatus();
        }

        private void InitializeDefaultKnowledgeBase()
        {
            // Добавляем сорта муки
            KnowledgeBase.Grades.Add(new FlourGrade { Name = "Пшеничная крупчатка" });
            KnowledgeBase.Grades.Add(new FlourGrade { Name = "Пшеничная высший сорт" });
            KnowledgeBase.Grades.Add(new FlourGrade { Name = "Пшеничная первый сорт" });
            KnowledgeBase.Grades.Add(new FlourGrade { Name = "Пшеничная второй сорт улучшенный" });
            KnowledgeBase.Grades.Add(new FlourGrade { Name = "Ржаная сеяная" });
            KnowledgeBase.Grades.Add(new FlourGrade { Name = "Ржаная обдирная" });

            // Добавляем свойства с глобальными диапазонами
            var ashProperty = new FlourProperty
            {
                Name = "Зольность (%)",
                IsInteger = false,
                PossibleValues = new PropertyValueRange { Min = 0, Max = 2 }
            };

            var residueProperty = new FlourProperty
            {
                Name = "Остаток на сите (%)",
                IsInteger = false,
                PossibleValues = new PropertyValueRange { Min = 0, Max = 100 }
            };

            var passProperty = new FlourProperty
            {
                Name = "Проход через сито (%)",
                IsInteger = false,
                PossibleValues = new PropertyValueRange { Min = 0, Max = 100 }
            };

            var glutenProperty = new FlourProperty
            {
                Name = "Содержание сырой клейковины (%)",
                IsInteger = false,
                PossibleValues = new PropertyValueRange { Min = 0, Max = 100 }
            };

            KnowledgeBase.Properties.Add(ashProperty);
            KnowledgeBase.Properties.Add(residueProperty);
            KnowledgeBase.Properties.Add(passProperty);
            KnowledgeBase.Properties.Add(glutenProperty);

            // Устанавливаем диапазоны для каждого сорта
            // Пшеничная крупчатка
            KnowledgeBase.Grades[0].PropertyRanges["Зольность (%)"] = new PropertyValueRange { Min = 0.5, Max = 0.7 };
            KnowledgeBase.Grades[0].PropertyRanges["Остаток на сите (%)"] = new PropertyValueRange { Min = 0, Max = 2 };
            KnowledgeBase.Grades[0].PropertyRanges["Проход через сито (%)"] = new PropertyValueRange { Min = 85, Max = 95 };
            KnowledgeBase.Grades[0].PropertyRanges["Содержание сырой клейковины (%)"] = new PropertyValueRange { Min = 25, Max = 30 };

            // Пшеничная высший сорт
            KnowledgeBase.Grades[1].PropertyRanges["Зольность (%)"] = new PropertyValueRange { Min = 0.5, Max = 0.6 };
            KnowledgeBase.Grades[1].PropertyRanges["Остаток на сите (%)"] = new PropertyValueRange { Min = 0, Max = 1 };
            KnowledgeBase.Grades[1].PropertyRanges["Проход через сито (%)"] = new PropertyValueRange { Min = 80, Max = 90 };
            KnowledgeBase.Grades[1].PropertyRanges["Содержание сырой клейковины (%)"] = new PropertyValueRange { Min = 30, Max = 35 };

            // Пшеничная первый сорт
            KnowledgeBase.Grades[2].PropertyRanges["Зольность (%)"] = new PropertyValueRange { Min = 0.7, Max = 0.8 };
            KnowledgeBase.Grades[2].PropertyRanges["Остаток на сите (%)"] = new PropertyValueRange { Min = 0, Max = 2 };
            KnowledgeBase.Grades[2].PropertyRanges["Проход через сито (%)"] = new PropertyValueRange { Min = 70, Max = 80 };
            KnowledgeBase.Grades[2].PropertyRanges["Содержание сырой клейковины (%)"] = new PropertyValueRange { Min = 28, Max = 30 };

            // Пшеничная второй сорт улучшенный
            KnowledgeBase.Grades[3].PropertyRanges["Зольность (%)"] = new PropertyValueRange { Min = 1.2, Max = 1.3 };
            KnowledgeBase.Grades[3].PropertyRanges["Остаток на сите (%)"] = new PropertyValueRange { Min = 0, Max = 2 };
            KnowledgeBase.Grades[3].PropertyRanges["Проход через сито (%)"] = new PropertyValueRange { Min = 55, Max = 65 };
            KnowledgeBase.Grades[3].PropertyRanges["Содержание сырой клейковины (%)"] = new PropertyValueRange { Min = 25, Max = 30 };

            // Ржаная сеяная
            KnowledgeBase.Grades[4].PropertyRanges["Зольность (%)"] = new PropertyValueRange { Min = 0.7, Max = 0.8 };
            KnowledgeBase.Grades[4].PropertyRanges["Остаток на сите (%)"] = new PropertyValueRange { Min = 0, Max = 2 };
            KnowledgeBase.Grades[4].PropertyRanges["Проход через сито (%)"] = new PropertyValueRange { Min = 85, Max = 95 };
            KnowledgeBase.Grades[4].PropertyRanges["Содержание сырой клейковины (%)"] = new PropertyValueRange { Min = 32, Max = 38 };

            // Ржаная обдирная
            KnowledgeBase.Grades[5].PropertyRanges["Зольность (%)"] = new PropertyValueRange { Min = 1.4, Max = 1.5 };
            KnowledgeBase.Grades[5].PropertyRanges["Остаток на сите (%)"] = new PropertyValueRange { Min = 0, Max = 2 };
            KnowledgeBase.Grades[5].PropertyRanges["Проход через сито (%)"] = new PropertyValueRange { Min = 45, Max = 55 };
            KnowledgeBase.Grades[5].PropertyRanges["Содержание сырой клейковины (%)"] = new PropertyValueRange { Min = 30, Max = 35 };
        }

        private void UpdateMLStatus()
        {
            if (_mlClassifier != null && _mlClassifier.IsTrained)
            {
                MLStatusTextBlock.Text = "Модель обучена";
                MLStatusTextBlock.Foreground = System.Windows.Media.Brushes.Green;
                UseMLClassificationButton.IsEnabled = true;
                ShowMetricsButton.IsEnabled = true;
            }
            else
            {
                MLStatusTextBlock.Text = "Модель не обучена";
                MLStatusTextBlock.Foreground = System.Windows.Media.Brushes.Red;
                UseMLClassificationButton.IsEnabled = false;
                ShowMetricsButton.IsEnabled = false;
            }
        }

        #region Навигация

        private void ShowKnowledgeEditor_Click(object sender, RoutedEventArgs e)
        {
            KnowledgeEditorPanel.Visibility = Visibility.Visible;
            DataInputPanel.Visibility = Visibility.Collapsed;
            KnowledgeViewerPanel.Visibility = Visibility.Collapsed;
            ResultPanel.Visibility = Visibility.Collapsed;
            RefreshAllEditorLists();
        }

        private void ShowDataInput_Click(object sender, RoutedEventArgs e)
        {
            KnowledgeEditorPanel.Visibility = Visibility.Collapsed;
            DataInputPanel.Visibility = Visibility.Visible;
            KnowledgeViewerPanel.Visibility = Visibility.Collapsed;
            ResultPanel.Visibility = Visibility.Collapsed;
            RefreshPropertyInputItems();
            UpdateMLStatus();
        }

        private void ShowKnowledgeViewer_Click(object sender, RoutedEventArgs e)
        {
            KnowledgeEditorPanel.Visibility = Visibility.Collapsed;
            DataInputPanel.Visibility = Visibility.Collapsed;
            KnowledgeViewerPanel.Visibility = Visibility.Visible;
            ResultPanel.Visibility = Visibility.Collapsed;
            RefreshKnowledgeViewer();
        }

        private void ShowResult_Click(object sender, RoutedEventArgs e)
        {
            KnowledgeEditorPanel.Visibility = Visibility.Collapsed;
            DataInputPanel.Visibility = Visibility.Collapsed;
            KnowledgeViewerPanel.Visibility = Visibility.Collapsed;
            ResultPanel.Visibility = Visibility.Visible;
        }

        #endregion

        #region Редактор знаний

        private void RefreshAllEditorLists()
        {
            GradesListBox.ItemsSource = null;
            GradesListBox.ItemsSource = KnowledgeBase.Grades;

            PropertiesListBox.ItemsSource = null;
            PropertiesListBox.ItemsSource = KnowledgeBase.Properties;

            PropertyForRangeComboBox.ItemsSource = null;
            PropertyForRangeComboBox.ItemsSource = KnowledgeBase.Properties;

            GradesForDescListBox.ItemsSource = null;
            GradesForDescListBox.ItemsSource = KnowledgeBase.Grades;

            GradeForValueComboBox.ItemsSource = null;
            GradeForValueComboBox.ItemsSource = KnowledgeBase.Grades;

            PropertyForValueComboBox.ItemsSource = null;
            PropertyForValueComboBox.ItemsSource = KnowledgeBase.Properties;

            RangesListBox.ItemsSource = null;
            RangesListBox.ItemsSource = KnowledgeBase.Properties.Select(p => $"{p.Name}: {p.PossibleValues}");
        }

        private void AddGrade_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(GradeNameTextBox.Text)) return;
            if (KnowledgeBase.Grades.Any(g => g.Name == GradeNameTextBox.Text))
            {
                MessageBox.Show("Сорт с таким именем уже существует.");
                return;
            }
            KnowledgeBase.Grades.Add(new FlourGrade { Name = GradeNameTextBox.Text });
            GradeNameTextBox.Clear();
            RefreshAllEditorLists();
            RefreshKnowledgeViewer();
        }

        private void DeleteGrade_Click(object sender, RoutedEventArgs e)
        {
            if (GradesListBox.SelectedItem is FlourGrade grade)
            {
                KnowledgeBase.Grades.Remove(grade);
                RefreshAllEditorLists();
                RefreshKnowledgeViewer();
            }
        }

        private void AddProperty_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(PropertyNameTextBox.Text)) return;
            if (KnowledgeBase.Properties.Any(p => p.Name == PropertyNameTextBox.Text))
            {
                MessageBox.Show("Свойство с таким именем уже существует.");
                return;
            }
            var prop = new FlourProperty
            {
                Name = PropertyNameTextBox.Text,
                IsInteger = IsIntegerCheckBox.IsChecked == true,
                PossibleValues = new PropertyValueRange { Min = 0, Max = 100 }
            };
            KnowledgeBase.Properties.Add(prop);
            PropertyNameTextBox.Clear();
            IsIntegerCheckBox.IsChecked = false;
            RefreshAllEditorLists();
            RefreshPropertyInputItems();
            RefreshKnowledgeViewer();
        }

        private void DeleteProperty_Click(object sender, RoutedEventArgs e)
        {
            if (PropertiesListBox.SelectedItem is FlourProperty prop)
            {
                KnowledgeBase.Properties.Remove(prop);
                foreach (var grade in KnowledgeBase.Grades)
                    grade.PropertyRanges.Remove(prop.Name);
                RefreshAllEditorLists();
                RefreshPropertyInputItems();
                RefreshKnowledgeViewer();
            }
        }

        private void SetRange_Click(object sender, RoutedEventArgs e)
        {
            if (PropertyForRangeComboBox.SelectedItem is FlourProperty prop)
            {
                if (double.TryParse(MinValueTextBox.Text, out double min) &&
                    double.TryParse(MaxValueTextBox.Text, out double max))
                {
                    if (min > max)
                    {
                        MessageBox.Show("min > max", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    prop.PossibleValues = new PropertyValueRange { Min = min, Max = max };
                    RangesListBox.ItemsSource = null;
                    RangesListBox.ItemsSource = KnowledgeBase.Properties.Select(p => $"{p.Name}: {p.PossibleValues}");
                }
            }
        }

        private void GradeForDesc_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (GradesForDescListBox.SelectedItem is FlourGrade grade)
            {
                _propertySelections.Clear();
                foreach (var prop in KnowledgeBase.Properties)
                {
                    _propertySelections.Add(new PropertySelection
                    {
                        Name = prop.Name,
                        IsSelected = grade.PropertyRanges.ContainsKey(prop.Name)
                    });
                }
                PropertiesCheckListView.ItemsSource = null;
                PropertiesCheckListView.ItemsSource = _propertySelections;

                foreach (var ps in _propertySelections)
                {
                    ps.PropertyChanged += (s, args) =>
                    {
                        if (args.PropertyName == nameof(PropertySelection.IsSelected))
                        {
                            var selection = s as PropertySelection;
                            if (selection.IsSelected)
                            {
                                if (!grade.PropertyRanges.ContainsKey(selection.Name))
                                    grade.PropertyRanges[selection.Name] = KnowledgeBase.Properties.First(p => p.Name == selection.Name).PossibleValues;
                            }
                            else
                            {
                                grade.PropertyRanges.Remove(selection.Name);
                            }
                            RefreshKnowledgeViewer();
                        }
                    };
                }
            }
        }

        private void GradeForValue_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Можно обновить комбобокс свойств
        }

        private void SaveGradePropertyRange_Click(object sender, RoutedEventArgs e)
        {
            if (GradeForValueComboBox.SelectedItem is FlourGrade grade &&
                PropertyForValueComboBox.SelectedItem is FlourProperty prop)
            {
                if (double.TryParse(ValueMinTextBox.Text, out double min) &&
                    double.TryParse(ValueMaxTextBox.Text, out double max))
                {
                    if (min > max)
                    {
                        MessageBox.Show("min > max", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    if (min < prop.PossibleValues.Min)
                    {
                        MessageBox.Show($"min={min} < глобального минимума {prop.PossibleValues.Min}",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    if (max > prop.PossibleValues.Max)
                    {
                        MessageBox.Show($"max={max} > глобального максимума {prop.PossibleValues.Max}",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    grade.PropertyRanges[prop.Name] = new PropertyValueRange { Min = min, Max = max };
                    MessageBox.Show("Диапазон сохранён.");
                    RefreshKnowledgeViewer();
                }
            }
        }

        private void CheckCompleteness_Click(object sender, RoutedEventArgs e)
        {
            (bool isComplete, string message) = KnowledgeBase.ValidateCompleteness();
            if (isComplete)
            {
                MessageBox.Show("ПРОВЕРКА ПРОЙДЕНА");
            }
            else
            {
                MessageBox.Show(message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        #endregion

        #region Ввод данных

        private void RefreshPropertyInputItems()
        {
            _propertyValueEntries.Clear();
            foreach (var prop in KnowledgeBase.Properties)
                _propertyValueEntries.Add(new PropertyValueEntry { Name = prop.Name });
            PropertyInputItemsControl.ItemsSource = null;
            PropertyInputItemsControl.ItemsSource = _propertyValueEntries;
        }

        private void Classify_Click(object sender, RoutedEventArgs e)
        {
            if (!KnowledgeBase.IsComplete())
            {
                MessageBox.Show("База знаний неполна, классификация может быть неточной.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            var sampleValues = new System.Collections.Generic.Dictionary<string, double>();
            bool hasAnyValue = false;

            foreach (var entry in _propertyValueEntries)
            {
                if (!string.IsNullOrWhiteSpace(entry.Value))
                {
                    if (!double.TryParse(entry.Value, out double val))
                    {
                        MessageBox.Show("Введите корректные числа", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var property = KnowledgeBase.Properties.First(p => p.Name == entry.Name);
                    if (val < property.PossibleValues.Min)
                    {
                        MessageBox.Show($"Значение свойства '{entry.Name}' ниже глобального минимума ({property.PossibleValues.Min})",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    if (val > property.PossibleValues.Max)
                    {
                        MessageBox.Show($"Значение свойства '{entry.Name}' выше глобального максимума ({property.PossibleValues.Max})",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    sampleValues[entry.Name] = val;
                    hasAnyValue = true;
                }
            }

            if (!hasAnyValue)
            {
                MessageBox.Show("Заполните хотя бы одно поле", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Логическая классификация
            var classifier = new FlourClassifier(KnowledgeBase);
            var result = classifier.Classify(sampleValues);

            string resultText;
            if (result.MatchingGrades.Any())
            {
                resultText = "Подходящие сорта муки (логический метод): " + string.Join(", ", result.MatchingGrades.Select(g => g.Name));
            }
            else
            {
                resultText = "Подходящих сортов не найдено (логический метод).";
            }

            MatchingGradesTextBlock.Text = resultText;
            ExplanationTextBlock.Text = result.Explanation;

            // Переключение на панель результата
            ShowResult_Click(null, null);
        }

        private void UseMLClassification_Click(object sender, RoutedEventArgs e)
        {
            if (_mlClassifier == null || !_mlClassifier.IsTrained)
            {
                MessageBox.Show("Модель не обучена", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var sampleValues = new System.Collections.Generic.Dictionary<string, double>();
            bool hasAnyValue = false;

            foreach (var entry in _propertyValueEntries)
            {
                if (!string.IsNullOrWhiteSpace(entry.Value))
                {
                    if (!double.TryParse(entry.Value, out double val))
                    {
                        MessageBox.Show("Введите корректные числа", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    sampleValues[entry.Name] = val;
                    hasAnyValue = true;
                }
            }

            if (!hasAnyValue)
            {
                MessageBox.Show("Заполните хотя бы одно поле", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string mlResult = _mlClassifier.Predict(sampleValues);

                // Также выполняем логическую классификацию для сравнения
                var classifier = new FlourClassifier(KnowledgeBase);
                var logicalResult = classifier.Classify(sampleValues);

                var sb = new System.Text.StringBuilder();
                sb.AppendLine($"Результат ML классификации: {mlResult}");
                sb.AppendLine();

                if (logicalResult.MatchingGrades.Any())
                {
                    sb.AppendLine("Логический метод определил: " + string.Join(", ", logicalResult.MatchingGrades.Select(g => g.Name)));
                }
                else
                {
                    sb.AppendLine("Логический метод не нашел подходящих сортов");
                }

                MatchingGradesTextBlock.Text = sb.ToString();
                ExplanationTextBlock.Text = $"ML модель предсказала сорт: {mlResult}\n\n" + logicalResult.Explanation;

                ShowResult_Click(null, null);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка классификации: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TrainMLModel_Click(object sender, RoutedEventArgs e)
        {
            if (!KnowledgeBase.IsComplete())
            {
                MessageBox.Show("База знаний неполна. Обучение модели невозможно.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                TrainMLModelButton.IsEnabled = false;
                TrainMLModelButton.Content = "Обучение...";

                _mlClassifier = new MLFlourClassifier(KnowledgeBase);
                var metrics = _mlClassifier.Train(100, 42);

                UpdateMLStatus();
                TrainMLModelButton.Content = "Обучить ML модель";
                TrainMLModelButton.IsEnabled = true;

                MessageBox.Show($"Модель успешно обучена!\nТочность: {metrics.Accuracy:P2}",
                    "Обучение завершено", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обучения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                TrainMLModelButton.Content = "Обучить ML модель";
                TrainMLModelButton.IsEnabled = true;
            }
        }

        private void ShowMetrics_Click(object sender, RoutedEventArgs e)
        {
            if (_mlClassifier == null || !_mlClassifier.IsTrained || _mlClassifier.Metrics == null)
            {
                MessageBox.Show("Модель не обучена или метрики недоступны.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string report = _mlClassifier.Metrics.GetReport();
            MessageBox.Show(report, "Метрики качества модели", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ViewKnowledgeFromInput_Click(object sender, RoutedEventArgs e)
        {
            ShowKnowledgeViewer_Click(null, null);
        }

        #endregion

        #region Просмотр базы знаний

        private void RefreshKnowledgeViewer()
        {
            GradeSelector.ItemsSource = null;
            GradeSelector.ItemsSource = KnowledgeBase.Grades;
            if (KnowledgeBase.Grades.Any())
                GradeSelector.SelectedIndex = 0;
        }

        private void GradeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (GradeSelector.SelectedItem is FlourGrade grade)
            {
                var displayList = new ObservableCollection<PropertyRangeDisplay>();
                foreach (var prop in KnowledgeBase.Properties)
                {
                    string rangeText = grade.PropertyRanges.ContainsKey(prop.Name)
                        ? grade.PropertyRanges[prop.Name].ToString()
                        : "не задано";
                    displayList.Add(new PropertyRangeDisplay { Name = prop.Name, Range = rangeText });
                }
                PropertyListView.ItemsSource = null;
                PropertyListView.ItemsSource = displayList;
            }
        }

        public class PropertyRangeDisplay
        {
            public string Name { get; set; }
            public string Range { get; set; }
        }

        #endregion
    }
}