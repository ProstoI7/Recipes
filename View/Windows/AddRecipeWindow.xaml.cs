using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using Recipes.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Path = System.IO.Path;

namespace Recipes.View.Windows
{
    public partial class AddRecipeWindow : Window
    {
        private readonly Рецепты2Context _db;
        private readonly int _currentUserId;
        private string _selectedImagePath = null;

        public ObservableCollection<Ингредиенты> AllIngredients { get; set; }
        public ObservableCollection<Категории> AllCategories { get; set; }
        public ObservableCollection<Теги> AllTags { get; set; }

        public ObservableCollection<Категории> SelectedCategories { get; set; } = new ObservableCollection<Категории>();
        public ObservableCollection<Теги> SelectedTags { get; set; } = new ObservableCollection<Теги>();
        public ObservableCollection<IngredientItem> RecipeIngredients { get; set; } = new ObservableCollection<IngredientItem>();
        public ObservableCollection<StepItem> RecipeSteps { get; set; } = new ObservableCollection<StepItem>();

        public class IngredientItem
        {
            public int IngredientId { get; set; }
            public string IngredientName { get; set; }
            public string Quantity { get; set; }
            public string Unit { get; set; }
        }

        public class StepItem
        {
            public int StepNumber { get; set; }
            public string Description { get; set; }
            public bool CanRemove { get; set; }
        }

        public AddRecipeWindow(int userId, string userRole)
        {
            InitializeComponent();
            _currentUserId = userId;
            _db = new Рецепты2Context();

            RecipeSteps.Add(new StepItem { StepNumber = 1, Description = "", CanRemove = false });

            Loaded += async (s, e) => await LoadDictionariesAsync();
        }

        private async Task LoadDictionariesAsync()
        {
            try
            {
                var categories = await _db.Категорииs.ToListAsync();
                var tags = await _db.Тегиs.ToListAsync();
                var ingredients = await _db.Ингредиентыs.ToListAsync();

                AllCategories = new ObservableCollection<Категории>(categories);
                AllTags = new ObservableCollection<Теги>(tags);
                AllIngredients = new ObservableCollection<Ингредиенты>(ingredients);

                CategoriesListBox.ItemsSource = AllCategories;
                TagsListBox.ItemsSource = AllTags;
                IngredientsListBox.ItemsSource = AllIngredients;

                SelectedCategoriesItemsControl.ItemsSource = SelectedCategories;
                SelectedTagsItemsControl.ItemsSource = SelectedTags;
                IngredientsItemsControl.ItemsSource = RecipeIngredients;
                StepsItemsControl.ItemsSource = RecipeSteps;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
            }
        }


        private void AddCategoryBtn_Click(object sender, RoutedEventArgs e)
        {
            var selectedItems = CategoriesListBox.SelectedItems.Cast<Категории>().ToList();
            foreach (var item in selectedItems)
            {
                if (!SelectedCategories.Contains(item))
                    SelectedCategories.Add(item);
            }
        }

        private void RemoveCategoryBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is Категории cat)
            {
                SelectedCategories.Remove(cat);
            }
            else
            {
            }
        }

        private async void AddNewCategoryBtn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SimpleInputDialog("Новая категория", "Введите название:");
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.Result))
            {
                string name = dialog.Result.Trim();
                if (AllCategories.Any(c => c.НазваниеКатегории.Equals(name, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show("Такая категория уже есть!");
                    return;
                }

                var newCat = new Категории { НазваниеКатегории = name };
                _db.Категорииs.Add(newCat);
                await _db.SaveChangesAsync();
                AllCategories.Add(newCat);
            }
        }

        private void ImageArea_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp",
                Title = "Выберите фото рецепта"
            };

            if (dlg.ShowDialog() == true)
            {
                _selectedImagePath = dlg.FileName;
                var bitmap = new BitmapImage(new Uri(_selectedImagePath));
                RecipeImage.Source = bitmap;
                ImagePlaceholder.Visibility = Visibility.Collapsed;
                RecipeImage.Visibility = Visibility.Visible;
            }
        }



        private void AddTagBtn_Click(object sender, RoutedEventArgs e)
        {
            var selectedItems = TagsListBox.SelectedItems.Cast<Теги>().ToList();
            foreach (var item in selectedItems)
            {
                if (!SelectedTags.Contains(item))
                    SelectedTags.Add(item);
            }
        }

        private void RemoveTagBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is Теги tag)
            {
                SelectedTags.Remove(tag);
            }
        }

        private async void AddNewTagBtn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SimpleInputDialog("Новый тег", "Введите название:");
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.Result))
            {
                string name = dialog.Result.Trim();
                if (AllTags.Any(t => t.НазваниеТега.Equals(name, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show("Такой тег уже есть!");
                    return;
                }

                var newTag = new Теги { НазваниеТега = name };
                _db.Тегиs.Add(newTag);
                await _db.SaveChangesAsync();
                AllTags.Add(newTag);
            }
        }


        private async void AddNewIngredientBtn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new IngredientInputDialog();
            if (dialog.ShowDialog() == true)
            {
                string name = dialog.IngredientName;
                if (string.IsNullOrWhiteSpace(name)) return;

                if (AllIngredients.Any(i => i.НазваниеИнгредиента.Equals(name, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show("Ингредиент уже существует!");
                    return;
                }

                var newIng = new Ингредиенты
                {
                    НазваниеИнгредиента = name,
                    ЕдиницаИзмерения = string.IsNullOrEmpty(dialog.Unit) ? "шт" : dialog.Unit
                };

                _db.Ингредиентыs.Add(newIng);
                await _db.SaveChangesAsync();
                AllIngredients.Add(newIng);
            }
        }

        private void AddIngredientToRecipeBtn_Click(object sender, RoutedEventArgs e)
        {
            if (IngredientsListBox.SelectedItem is Ингредиенты selectedIng)
            {
                if (RecipeIngredients.Any(ri => ri.IngredientId == selectedIng.IdИнгредиента))
                {
                    MessageBox.Show("Ингредиент уже добавлен в рецепт.");
                    return;
                }

                RecipeIngredients.Add(new IngredientItem
                {
                    IngredientId = selectedIng.IdИнгредиента,
                    IngredientName = selectedIng.НазваниеИнгредиента,
                    Quantity = "1",
                    Unit = selectedIng.ЕдиницаИзмерения
                });
            }
            else
            {
                MessageBox.Show("Выберите ингредиент из списка слева.");
            }
        }

        private void RemoveIngredient_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is IngredientItem item)
            {
                RecipeIngredients.Remove(item);
            }
        }

        private void AddStep_Click(object sender, RoutedEventArgs e)
        {
            int nextStep = RecipeSteps.Count + 1;
            RecipeSteps.Add(new StepItem { StepNumber = nextStep, Description = "", CanRemove = true });
            UpdateStepsState();
        }

        private void RemoveStep_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is StepItem item)
            {
                if (RecipeSteps.Count <= 1)
                {
                    MessageBox.Show("Должен быть хотя бы один шаг.");
                    return;
                }
                RecipeSteps.Remove(item);
                UpdateStepsState();
            }
        }

        private void UpdateStepsState()
        {
            for (int i = 0; i < RecipeSteps.Count; i++)
            {
                RecipeSteps[i].StepNumber = i + 1;
                RecipeSteps[i].CanRemove = RecipeSteps.Count > 1;
            }
            StepsItemsControl.Items.Refresh();
        }


        private async void SaveRecipe_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                MessageBox.Show("Введите название рецепта.");
                return;
            }
            if (!int.TryParse(CookingTimeTextBox.Text, out int time) || time <= 0)
            {
                MessageBox.Show("Укажите корректное время (мин).");
                return;
            }
            if (!int.TryParse(ServingsTextBox.Text, out int servings) || servings <= 0)
            {
                MessageBox.Show("Укажите корректное кол-во порций.");
                return;
            }
            if (SelectedCategories.Count == 0)
            {
                MessageBox.Show("Выберите хотя бы одну категорию.");
                return;
            }
            if (RecipeIngredients.Count == 0)
            {
                MessageBox.Show("Добавьте ингредиенты.");
                return;
            }
            if (RecipeSteps.Any(s => string.IsNullOrWhiteSpace(s.Description)))
            {
                MessageBox.Show("Заполните описание всех шагов.");
                return;
            }

            try
            {
                var newRecipe = new Рецепты
                {
                    Название = NameTextBox.Text,
                    Описание = DescriptionTextBox.Text,
                    ВремяПриготовления = time,
                    КоличествоПорций = servings,
                    Сложность = (DifficultyComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "средняя",
                    ДатаСоздания = DateTime.Now,
                    ДатаОбновления = DateTime.Now,
                    IdПользователя = _currentUserId
                };

                if (!string.IsNullOrEmpty(_selectedImagePath))
                {
                    string savedName = await SaveImageToFolderAsync(_selectedImagePath);
                    newRecipe.ИзображениеРецепта = savedName;
                }

                foreach (var cat in SelectedCategories) newRecipe.IdКатегорииs.Add(cat);
                foreach (var tag in SelectedTags) newRecipe.IdТегаs.Add(tag);

                foreach (var ing in RecipeIngredients)
                {
                    newRecipe.ИнгредиентыРецептаs.Add(new ИнгредиентыРецепта
                    {
                        IdИнгредиента = ing.IngredientId,
                        Количество = decimal.TryParse(ing.Quantity, out decimal q) ? q : 1
                    });
                }

                foreach (var step in RecipeSteps)
                {
                    newRecipe.ШагиПриготовленияs.Add(new ШагиПриготовления
                    {
                        НомерШага = step.StepNumber,
                        ОписаниеШага = step.Description
                    });
                }

                _db.Рецептыs.Add(newRecipe);
                await _db.SaveChangesAsync();

                MessageBox.Show("Рецепт успешно создан!", "Успех");
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}\n{ex.InnerException?.Message}");
            }
        }

        private async Task<string> SaveImageToFolderAsync(string sourcePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!File.Exists(sourcePath)) return null;

                    string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "RecipeImages");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                    string ext = Path.GetExtension(sourcePath).ToLower();
                    string fileName = $"recipe_{Guid.NewGuid():N}{ext}";
                    string destPath = Path.Combine(folder, fileName);

                    File.Copy(sourcePath, destPath, true);
                    return fileName;
                }
                catch
                {
                    return null;
                }
            });
        }

        private void CancelBtn_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        public class SimpleInputDialog : Window
        {
            public string Result { get; private set; }
            private TextBox inputTextBox;
            public SimpleInputDialog(string title, string prompt)
            {
                Title = title; Width = 300; Height = 150; WindowStartupLocation = WindowStartupLocation.CenterScreen;
                inputTextBox = new TextBox { Margin = new Thickness(10), Height = 30 };
                var btn = new Button { Content = "OK", IsDefault = true, Height = 30, Margin = new Thickness(10) };
                btn.Click += (s, e) => { Result = inputTextBox.Text; DialogResult = true; };

                var panel = new StackPanel();
                panel.Children.Add(new TextBlock { Text = prompt, Margin = new Thickness(10) });
                panel.Children.Add(inputTextBox);
                panel.Children.Add(btn);
                Content = panel;
            }
        }

        public class IngredientInputDialog : Window
        {
            public string IngredientName { get; private set; }
            public string Unit { get; private set; }
            private TextBox _nameBox, _unitBox;

            public IngredientInputDialog()
            {
                Title = "Новый ингредиент"; Width = 300; Height = 220; WindowStartupLocation = WindowStartupLocation.CenterScreen;
                _nameBox = new TextBox { Margin = new Thickness(5) };
                _unitBox = new TextBox { Margin = new Thickness(5), Text = "шт" };
                var btn = new Button { Content = "OK", IsDefault = true, Height = 30, Margin = new Thickness(5) };
                btn.Click += (s, e) => { IngredientName = _nameBox.Text; Unit = _unitBox.Text; DialogResult = true; };

                var panel = new StackPanel { Margin = new Thickness(10) };
                panel.Children.Add(new TextBlock { Text = "Название:" });
                panel.Children.Add(_nameBox);
                panel.Children.Add(new TextBlock { Text = "Ед. измерения:" });
                panel.Children.Add(_unitBox);
                panel.Children.Add(btn);
                Content = panel;
            }
        }
    }
}