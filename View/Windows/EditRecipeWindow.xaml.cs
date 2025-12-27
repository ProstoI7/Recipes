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
using System.Windows.Media.Imaging;
using Path = System.IO.Path;

namespace Recipes.View.Windows
{
    public partial class EditRecipeWindow : Window
    {
        private readonly Рецепты2Context _db;
        private readonly Рецепты _originalRecipe;
        private readonly int _currentUserId;

        public ObservableCollection<Ингредиенты> AllIngredients { get; set; }
        public ObservableCollection<Категории> AllCategories { get; set; }
        public ObservableCollection<Теги> AllTags { get; set; }

        public ObservableCollection<Категории> SelectedCategories { get; set; } = new ObservableCollection<Категории>();
        public ObservableCollection<Теги> SelectedTags { get; set; } = new ObservableCollection<Теги>();
        public ObservableCollection<IngredientItem> RecipeIngredients { get; set; } = new ObservableCollection<IngredientItem>();
        public ObservableCollection<StepItem> RecipeSteps { get; set; } = new ObservableCollection<StepItem>();

        private string _selectedImagePath = null;
        private string _originalImagePath = null;
        private byte[] _newImageData = null;

        public event EventHandler<Рецепты> RecipeUpdated;

        public class IngredientItem
        {
            public int? IngredientId { get; set; }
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

        public EditRecipeWindow(Рецепты recipeToEdit, int userId)
        {
            InitializeComponent();
            _originalRecipe = recipeToEdit;
            _currentUserId = userId;
            _db = new Рецепты2Context();


            Loaded += async (s, e) => await LoadDataAsync();
        }


        private async Task LoadDataAsync()
        {
                var fullRecipe = await _db.Рецептыs
                    .Include(r => r.ИнгредиентыРецептаs).ThenInclude(ir => ir.IdИнгредиентаNavigation)
                    .Include(r => r.ШагиПриготовленияs)
                    .Include(r => r.IdКатегорииs)
                    .Include(r => r.IdТегаs)
                    .FirstOrDefaultAsync(r => r.IdРецепта == _originalRecipe.IdРецепта);

                if (fullRecipe == null)
                {
                    MessageBox.Show("Рецепт не найден!", "Ошибка");
                    Close();
                    return;
                }

                _originalImagePath = fullRecipe.ИзображениеРецепта;

                var ingredients = await _db.Ингредиентыs.ToListAsync();
                var categories = await _db.Категорииs.ToListAsync();
                var tags = await _db.Тегиs.ToListAsync();

                AllIngredients = new ObservableCollection<Ингредиенты>(ingredients);
                AllCategories = new ObservableCollection<Категории>(categories);
                AllTags = new ObservableCollection<Теги>(tags);

                SelectedCategories = new ObservableCollection<Категории>(fullRecipe.IdКатегорииs);
                SelectedTags = new ObservableCollection<Теги>(fullRecipe.IdТегаs);

                RecipeIngredients.Clear();
                foreach (var item in fullRecipe.ИнгредиентыРецептаs)
                {
                    RecipeIngredients.Add(new IngredientItem
                    {
                        IngredientId = item.IdИнгредиента,
                        IngredientName = item.IdИнгредиентаNavigation.НазваниеИнгредиента,
                        Quantity = item.Количество.ToString(),
                        Unit = item.IdИнгредиентаNavigation.ЕдиницаИзмерения ?? "шт"
                    });
                }

                RecipeSteps.Clear();
                foreach (var step in fullRecipe.ШагиПриготовленияs.OrderBy(s => s.НомерШага))
                {
                    RecipeSteps.Add(new StepItem
                    {
                        StepNumber = step.НомерШага,
                        Description = step.ОписаниеШага,
                        CanRemove = step.НомерШага > 1
                    });
                }

                IngredientsListBox.ItemsSource = AllIngredients;
                CategoriesListBox.ItemsSource = AllCategories;
                TagsListBox.ItemsSource = AllTags;

                IngredientsItemsControl.ItemsSource = RecipeIngredients;
                StepsItemsControl.ItemsSource = RecipeSteps;
                SelectedCategoriesItemsControl.ItemsSource = SelectedCategories;
                SelectedTagsItemsControl.ItemsSource = SelectedTags;

                InitializeFormFields();
            
        }

        private void InitializeFormFields()
        {
            NameTextBox.Text = _originalRecipe.Название;
            DescriptionTextBox.Text = _originalRecipe.Описание ?? "";
            CookingTimeTextBox.Text = _originalRecipe.ВремяПриготовления?.ToString() ?? "30";
            ServingsTextBox.Text = _originalRecipe.КоличествоПорций?.ToString() ?? "2";

            if (!string.IsNullOrEmpty(_originalRecipe.Сложность))
            {
                foreach (ComboBoxItem item in DifficultyComboBox.Items)
                {
                    if (item.Content.ToString().Equals(_originalRecipe.Сложность, StringComparison.OrdinalIgnoreCase))
                    {
                        DifficultyComboBox.SelectedItem = item;
                        break;
                    }
                }
            }
            LoadRecipeImage(_originalRecipe.ИзображениеРецепта);
        }


        private void LoadRecipeImage(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return;

            string imagePath = FindFile(fileName);
            if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad; 
                    bitmap.UriSource = new Uri(imagePath, UriKind.Absolute);
                    bitmap.EndInit();
                    bitmap.Freeze();

                    RecipeImage.Source = bitmap;
                    ImagePlaceholder.Visibility = Visibility.Collapsed;
                    RecipeImage.Visibility = Visibility.Visible;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка загрузки картинки: {ex.Message}");
                }
            }
        }

        private string FindFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;
            if (File.Exists(fileName)) return fileName;

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string projectDir = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\"));

            var pathsToCheck = new System.Collections.Generic.List<string>
            {
                Path.Combine(baseDir, fileName),
                Path.Combine(projectDir, fileName)
            };

            if (fileName.Contains("Source"))
            {
                string typoName = fileName.Replace("Source", "Sourse");
                pathsToCheck.Add(Path.Combine(baseDir, typoName));
                pathsToCheck.Add(Path.Combine(projectDir, typoName));
            }
            else if (fileName.Contains("Sourse"))
            {
                string fixName = fileName.Replace("Sourse", "Source");
                pathsToCheck.Add(Path.Combine(baseDir, fixName));
                pathsToCheck.Add(Path.Combine(projectDir, fixName));
            }

            if (!fileName.Contains("\\") && !fileName.Contains("/"))
            {
                pathsToCheck.Add(Path.Combine(projectDir, "Sourse", "BaseRecipes", fileName));
                pathsToCheck.Add(Path.Combine(projectDir, "Sourse", fileName));
                pathsToCheck.Add(Path.Combine(baseDir, "Sourse", "BaseRecipes", fileName));
                pathsToCheck.Add(Path.Combine(projectDir, "RecipeImages", fileName));
                pathsToCheck.Add(Path.Combine(baseDir, "RecipeImages", fileName));
            }

            foreach (var path in pathsToCheck)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            System.Diagnostics.Debug.WriteLine($"[ФАТАЛЬНО] Файл так и не найден: {fileName}");
            return null;
        }

        private void ImageArea_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Image files (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|All files (*.*)|*.*",
                Title = "Выберите изображение"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                _selectedImagePath = openFileDialog.FileName;
                _newImageData = File.ReadAllBytes(_selectedImagePath);

                var bitmap = new BitmapImage(new Uri(_selectedImagePath));
                RecipeImage.Source = bitmap;
                ImagePlaceholder.Visibility = Visibility.Collapsed;
                RecipeImage.Visibility = Visibility.Visible;
            }
        }


        private async void AddNewCategoryBtn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SimpleInputDialog("Добавление категории", "Введите название категории:");
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.Result))
            {
                string name = dialog.Result.Trim();
                if (AllCategories.Any(c => c.НазваниеКатегории.Equals(name, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show("Такая категория уже существует", "Инфо");
                    return;
                }

                var newCategory = new Категории { НазваниеКатегории = name };
                _db.Категорииs.Add(newCategory);
                await _db.SaveChangesAsync();

                AllCategories.Add(newCategory);
            }
        }

        private void AddCategoryBtn_Click(object sender, RoutedEventArgs e)
        {
            var itemsToAdd = CategoriesListBox.SelectedItems.Cast<Категории>().ToList();
            foreach (var item in itemsToAdd)
            {
                if (!SelectedCategories.Contains(item))
                {
                    SelectedCategories.Add(item);
                }
            }
        }

        private void RemoveCategoryBtn_Click(object sender, RoutedEventArgs e)
        {
            var itemsToRemove = CategoriesListBox.SelectedItems.Cast<Категории>().ToList();

            foreach (var item in itemsToRemove)
            {
                if (SelectedCategories.Contains(item))
                {
                    SelectedCategories.Remove(item);
                }
            }
        }

        private async void AddNewTagBtn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SimpleInputDialog("Добавление тега", "Введите название тега:");
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.Result))
            {
                string name = dialog.Result.Trim();
                if (AllTags.Any(t => t.НазваниеТега.Equals(name, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show("Такой тег уже существует", "Инфо");
                    return;
                }

                var newTag = new Теги { НазваниеТега = name };
                _db.Тегиs.Add(newTag);
                await _db.SaveChangesAsync();

                AllTags.Add(newTag);
                MessageBox.Show("Тег добавлен", "Успех");
            }
        }

        private void AddTagBtn_Click(object sender, RoutedEventArgs e)
        {
            var itemsToAdd = TagsListBox.SelectedItems.Cast<Теги>().ToList();
            foreach (var item in itemsToAdd)
            {
                if (!SelectedTags.Contains(item))
                {
                    SelectedTags.Add(item);
                }
            }
        }

        private void RemoveTagBtn_Click(object sender, RoutedEventArgs e)
        {
            var itemsToRemove = TagsListBox.SelectedItems.Cast<Теги>().ToList();
            foreach (var item in itemsToRemove)
            {
                SelectedTags.Remove(item);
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
                    MessageBox.Show("Такой ингредиент уже существует", "Инфо");
                    return;
                }

                var newIngredient = new Ингредиенты
                {
                    НазваниеИнгредиента = name,
                    ЕдиницаИзмерения = string.IsNullOrWhiteSpace(dialog.Unit) ? "шт" : dialog.Unit
                };

                _db.Ингредиентыs.Add(newIngredient);
                await _db.SaveChangesAsync();

                AllIngredients.Add(newIngredient);
                MessageBox.Show("Ингредиент добавлен", "Успех");
            }
        }

        private void AddIngredientToRecipeBtn_Click(object sender, RoutedEventArgs e)
        {
            if (IngredientsListBox.SelectedItem is Ингредиенты selectedIngredient)
            {
                if (RecipeIngredients.Any(i => i.IngredientId == selectedIngredient.IdИнгредиента))
                {
                    MessageBox.Show("Этот ингредиент уже добавлен", "Инфо");
                    return;
                }

                RecipeIngredients.Add(new IngredientItem
                {
                    IngredientId = selectedIngredient.IdИнгредиента,
                    IngredientName = selectedIngredient.НазваниеИнгредиента,
                    Quantity = "1",
                    Unit = selectedIngredient.ЕдиницаИзмерения ?? "шт"
                });
            }
            else
            {
                MessageBox.Show("Выберите ингредиент из списка", "Ошибка");
            }
        }

        private void RemoveIngredient_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is IngredientItem item)
            {
                RecipeIngredients.Remove(item);
            }
        }

        private void AddStep_Click(object sender, RoutedEventArgs e)
        {
            int stepNumber = RecipeSteps.Count + 1;
            RecipeSteps.Add(new StepItem
            {
                StepNumber = stepNumber,
                Description = "",
                CanRemove = true 
            });
            RecalculateSteps();
        }

        private void RemoveStep_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is StepItem item)
            {
                if (RecipeSteps.Count <= 1)
                {
                    MessageBox.Show("Должен быть хотя бы один шаг", "Инфо");
                    return;
                }
                RecipeSteps.Remove(item);
                RecalculateSteps();
            }
        }

        private void RecalculateSteps()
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
            if (!ValidateInput(out int cookingTime, out int servings)) return;

                var recipeToUpdate = await _db.Рецептыs
                    .Include(r => r.ИнгредиентыРецептаs)
                    .Include(r => r.ШагиПриготовленияs)
                    .Include(r => r.IdКатегорииs)
                    .Include(r => r.IdТегаs)
                    .FirstOrDefaultAsync(r => r.IdРецепта == _originalRecipe.IdРецепта);

                if (recipeToUpdate == null)
                {
                    MessageBox.Show("Рецепт не найден в БД!", "Ошибка");
                    return;
                }

                recipeToUpdate.Название = NameTextBox.Text;
                recipeToUpdate.Описание = DescriptionTextBox.Text;
                recipeToUpdate.ВремяПриготовления = cookingTime;
                recipeToUpdate.Сложность = (DifficultyComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "средняя";
                recipeToUpdate.КоличествоПорций = servings;
                recipeToUpdate.ДатаОбновления = DateTime.Now;

                await HandleImageUpdateAsync(recipeToUpdate);


                UpdateCollection(recipeToUpdate.IdКатегорииs, SelectedCategories, c => c.IdКатегории);
                UpdateCollection(recipeToUpdate.IdТегаs, SelectedTags, t => t.IdТега);

                recipeToUpdate.ИнгредиентыРецептаs.Clear();
                foreach (var ingItem in RecipeIngredients)
                {
                    if (ingItem.IngredientId.HasValue)
                    {
                        recipeToUpdate.ИнгредиентыРецептаs.Add(new ИнгредиентыРецепта
                        {
                            IdРецепта = recipeToUpdate.IdРецепта,
                            IdИнгредиента = ingItem.IngredientId.Value,
                            Количество = decimal.TryParse(ingItem.Quantity, out decimal q) ? q : 1
                        });
                    }
                }

                recipeToUpdate.ШагиПриготовленияs.Clear();
                foreach (var stepItem in RecipeSteps)
                {
                    recipeToUpdate.ШагиПриготовленияs.Add(new ШагиПриготовления
                    {
                        IdРецепта = recipeToUpdate.IdРецепта,
                        НомерШага = stepItem.StepNumber,
                        ОписаниеШага = stepItem.Description
                    });
                }

                await _db.SaveChangesAsync();

                _originalRecipe.Название = recipeToUpdate.Название;
                _originalRecipe.ИзображениеРецепта = recipeToUpdate.ИзображениеРецепта;

                MessageBox.Show("Рецепт успешно обновлен!", "Успех");
                RecipeUpdated?.Invoke(this, _originalRecipe);
                DialogResult = true;
                Close();
            
        }

        private void UpdateCollection<TEntity, TKey>(ICollection<TEntity> dbCollection, IEnumerable<TEntity> newCollection, Func<TEntity, TKey> keySelector) where TEntity : class
        {
            var newIds = newCollection.Select(keySelector).ToHashSet();

            var toRemove = dbCollection.Where(x => !newIds.Contains(keySelector(x))).ToList();
            foreach (var item in toRemove) dbCollection.Remove(item);

            var currentIds = dbCollection.Select(keySelector).ToHashSet();
            foreach (var item in newCollection)
            {
                if (!currentIds.Contains(keySelector(item)))
                {
                    if (_db.Entry(item).State == EntityState.Detached)
                        _db.Attach(item);

                    dbCollection.Add(item);
                }
            }
        }

        private bool ValidateInput(out int cookingTime, out int servings)
        {
            cookingTime = 0;
            servings = 0;

            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                MessageBox.Show("Введите название рецепта", "Ошибка");
                return false;
            }
            if (!int.TryParse(CookingTimeTextBox.Text, out cookingTime) || cookingTime <= 0)
            {
                MessageBox.Show("Некорректное время приготовления", "Ошибка");
                return false;
            }
            if (!int.TryParse(ServingsTextBox.Text, out servings) || servings <= 0)
            {
                MessageBox.Show("Некорректное количество порций", "Ошибка");
                return false;
            }
            if (SelectedCategories.Count == 0)
            {
                MessageBox.Show("Выберите категорию", "Ошибка");
                return false;
            }
            if (RecipeIngredients.Count == 0)
            {
                MessageBox.Show("Добавьте ингредиенты", "Ошибка");
                return false;
            }
            if (RecipeSteps.Any(s => string.IsNullOrWhiteSpace(s.Description)))
            {
                MessageBox.Show("Заполните описание всех шагов", "Ошибка");
                return false;
            }
            return true;
        }

        private async Task HandleImageUpdateAsync(Рецепты recipeToUpdate)
        {
            if (_newImageData != null && !string.IsNullOrEmpty(_selectedImagePath))
            {
                string savedFileName = await SaveImageToFolderAsync(_selectedImagePath);
                if (!string.IsNullOrEmpty(savedFileName))
                {
                    if (!string.IsNullOrEmpty(_originalImagePath))
                        DeleteOldImage(_originalImagePath);

                    recipeToUpdate.ИзображениеРецепта = savedFileName;
                }
            }
            else if (_selectedImagePath == null && _originalImagePath != null && recipeToUpdate.ИзображениеРецепта == null)
            {
                DeleteOldImage(_originalImagePath);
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
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка сохранения фото: {ex.Message}");
                    return null;
                }
            });
        }

        private void DeleteOldImage(string fileName)
        {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "RecipeImages", fileName);
                if (File.Exists(path)) File.Delete(path);
            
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