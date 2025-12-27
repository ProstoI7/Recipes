using Microsoft.EntityFrameworkCore;
using Recipes.Models;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Path = System.IO.Path;

namespace Recipes.View.Windows
{
    public partial class RecipeDetailsWindow : Window
    {
        private Рецепты _recipe;
        private readonly int _currentUserId;
        private readonly string _currentUserRole;
        private readonly Рецепты2Context _db;
        private bool _isInFavorites = false;

        public event EventHandler<RecipeDeletedEventArgs> RecipeDeleted;
        public event EventHandler<RecipeUpdatedEventArgs> RecipeUpdated;

        public RecipeDetailsWindow(Рецепты recipe, int userId, string userRole)
        {
            InitializeComponent();

            _recipe = recipe;
            _currentUserId = userId;
            _currentUserRole = userRole ?? "Гость";
            _db = new Рецепты2Context();

            Title = _recipe.Название;
            RecipeTitle.Text = _recipe.Название;

            Loaded += async (s, e) => await LoadRecipeDetailsAsync();
        }

        private async Task LoadRecipeDetailsAsync()
        {
            var fullRecipe = await _db.Рецептыs
                .Include(r => r.IdПользователяNavigation)
                .Include(r => r.ИнгредиентыРецептаs)
                    .ThenInclude(ir => ir.IdИнгредиентаNavigation)
                .Include(r => r.ШагиПриготовленияs)
                .Include(r => r.IdКатегорииs)
                .FirstOrDefaultAsync(r => r.IdРецепта == _recipe.IdРецепта);

            if (fullRecipe == null)
            {
                MessageBox.Show("Рецепт не найден (возможно, он был удален).");
                Close();
                return;
            }

            _recipe = fullRecipe;
            UpdateUi();
            CheckUserPermissions();
            await CheckIfInFavoritesAsync();
            LoadRecipeImage();

        }

        private void UpdateUi()
        {
            RecipeTitle.Text = _recipe.Название;
            CookingTime.Text = $"⏱ {_recipe.ВремяПриготовления} мин";
            Difficulty.Text = $"🧩 {_recipe.Сложность}";

            var firstCategory = _recipe.IdКатегорииs.FirstOrDefault();
            Category.Text = firstCategory != null ? $"📂 {firstCategory.НазваниеКатегории}" : "📂 Без категории";

            Author.Text = $"👤 {_recipe.IdПользователяNavigation?.ИмяПользователя ?? "Неизвестный автор"}";
            DescriptionText.Text = _recipe.Описание ?? "Описание отсутствует";

            StepsList.ItemsSource = _recipe.ШагиПриготовленияs.OrderBy(s => s.НомерШага).ToList();

            IngredientsList.ItemsSource = _recipe.ИнгредиентыРецептаs
                .Where(ir => ir.IdИнгредиентаNavigation != null)
                .OrderBy(ir => ir.IdИнгредиентаNavigation.НазваниеИнгредиента)
                .ToList();
        }

        private void LoadRecipeImage()
        {
            if (!string.IsNullOrEmpty(_recipe.ИзображениеРецепта))
            {
                string imagePath = FindFile(_recipe.ИзображениеРецепта);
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
                        NoImageText.Visibility = Visibility.Collapsed;
                        RecipeImage.Visibility = Visibility.Visible;
                    }
                    catch
                    {
                        ShowDefaultImage();
                    }
                }
                else
                {
                    ShowDefaultImage();
                }
            }
            else
            {
                ShowDefaultImage();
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

        private void ShowDefaultImage()
        {
            RecipeImage.Source = null;
            RecipeImage.Visibility = Visibility.Collapsed;
            NoImageText.Visibility = Visibility.Visible;
            NoImageText.Text = "📷 Нет изображения";
        }

        private void CheckUserPermissions()
        {
            if (_currentUserRole == "Гость")
            {
                AddToFavoritesButton.Visibility = Visibility.Collapsed;
            }

            if (_recipe.IdПользователя != _currentUserId && _currentUserRole != "Администратор") // Админ может удалять чужое, если нужно
            {
                EditButton.Visibility = Visibility.Collapsed;
                DeleteButton.Visibility = Visibility.Collapsed;
            }
            else
            {
                EditButton.Visibility = Visibility.Visible;
                DeleteButton.Visibility = Visibility.Visible;
            }
        }

        private async Task CheckIfInFavoritesAsync()
        {
            if (_currentUserRole == "Гость") return;

            _isInFavorites = await _db.ИзбранныеРецептыs
                .AnyAsync(f => f.IdПользователя == _currentUserId && f.IdРецепта == _recipe.IdРецепта);

            UpdateFavoriteButton();
        }

        private void UpdateFavoriteButton()
        {
            if (_isInFavorites)
            {
                AddToFavoritesButton.Content = "★ Удалить из избранного";
                AddToFavoritesButton.ToolTip = "Удалить этот рецепт из вашего списка избранного";
            }
            else
            {
                AddToFavoritesButton.Content = "⭐ Добавить в избранное";
                AddToFavoritesButton.ToolTip = "Добавить этот рецепт в ваш список избранного";
            }
        }

        private async void AddToFavoritesButton_Click(object sender, RoutedEventArgs e)
        {
            AddToFavoritesButton.IsEnabled = false;
            try
            {
                if (_isInFavorites)
                {
                    var favorite = await _db.ИзбранныеРецептыs
                        .FirstOrDefaultAsync(f => f.IdПользователя == _currentUserId && f.IdРецепта == _recipe.IdРецепта);

                    if (favorite != null)
                    {
                        _db.ИзбранныеРецептыs.Remove(favorite);
                        await _db.SaveChangesAsync();
                        _isInFavorites = false;
                    }
                }
                else
                {
                    var favorite = new ИзбранныеРецепты
                    {
                        IdПользователя = _currentUserId,
                        IdРецепта = _recipe.IdРецепта,
                        ДатаДобавления = DateTime.Now
                    };

                    _db.ИзбранныеРецептыs.Add(favorite);
                    await _db.SaveChangesAsync();
                    _isInFavorites = true;
                }
                UpdateFavoriteButton();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
            finally
            {
                AddToFavoritesButton.IsEnabled = true;
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            var editRecipeWindow = new EditRecipeWindow(_recipe, _currentUserId);
            editRecipeWindow.Owner = this;
            editRecipeWindow.RecipeUpdated += async (s, updatedRecipe) =>
            {
                await LoadRecipeDetailsAsync();
                RecipeUpdated?.Invoke(this, new RecipeUpdatedEventArgs(_recipe));
            };
            editRecipeWindow.ShowDialog();
        }

        private async void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                $"Вы уверены, что хотите удалить рецепт \"{_recipe.Название}\"?\nЭто действие нельзя отменить!",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            var recipeToDelete = await _db.Рецептыs
                .Include(r => r.ИнгредиентыРецептаs)
                .Include(r => r.ШагиПриготовленияs)
                .Include(r => r.ИзбранныеРецептыs)
                .Include(r => r.РецептыВКнигахs)
                .Include(r => r.IdКатегорииs)
                .Include(r => r.IdТегаs)
                .FirstOrDefaultAsync(r => r.IdРецепта == _recipe.IdРецепта);

            if (recipeToDelete == null)
            {
                MessageBox.Show("Рецепт уже не существует.");
                Close();
                return;
            }

            recipeToDelete.IdКатегорииs.Clear();
            recipeToDelete.IdТегаs.Clear();

            _db.ИнгредиентыРецептаs.RemoveRange(recipeToDelete.ИнгредиентыРецептаs);
            _db.ШагиПриготовленияs.RemoveRange(recipeToDelete.ШагиПриготовленияs);
            _db.ИзбранныеРецептыs.RemoveRange(recipeToDelete.ИзбранныеРецептыs);

            if (recipeToDelete.РецептыВКнигахs != null)
                _db.РецептыВКнигахs.RemoveRange(recipeToDelete.РецептыВКнигахs);

            _db.Рецептыs.Remove(recipeToDelete);
            await _db.SaveChangesAsync();

            MessageBox.Show($"Рецепт \"{_recipe.Название}\" успешно удален!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

            RecipeDeleted?.Invoke(this, new RecipeDeletedEventArgs(_recipe.IdРецепта));
            DialogResult = true;
            Close();

        }

        public class RecipeDeletedEventArgs : EventArgs
        {
            public int RecipeId { get; }
            public RecipeDeletedEventArgs(int recipeId) => RecipeId = recipeId;
        }

        public class RecipeUpdatedEventArgs : EventArgs
        {
            public Рецепты Recipe { get; }
            public RecipeUpdatedEventArgs(Рецепты recipe) => Recipe = recipe;
        }
    }
}