using Microsoft.Win32;
using Recipes.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.EntityFrameworkCore;

namespace Recipes.View.Windows
{
    public partial class AddBoockWindow : Window
    {
        public event EventHandler<КулинарныеКниги> BookAdded;

        private readonly Рецепты2Context _db;
        private readonly int _currentUserId;
        private List<AddRecipeItem> _availableRecipes = new List<AddRecipeItem>();

        private string _selectedImagePath = null;
        private byte[] _imageData = null;

        public AddBoockWindow(int userId)
        {
            InitializeComponent();
            _db = new Рецепты2Context();
            _currentUserId = userId;

            LoadAvailableRecipes();
            ClearImage();
        }

        private void LoadAvailableRecipes()
        {
            var currentUser = _db.Пользователиs.AsNoTracking()
                .FirstOrDefault(u => u.IdПользователя == _currentUserId);

            var query = _db.Рецептыs.Include(r => r.IdПользователяNavigation)
                .AsNoTracking().AsQueryable();

            if (currentUser?.Роль == "Пользователь")
            {
                query = query.Where(r => r.IdПользователя == _currentUserId ||
                                         r.IdПользователяNavigation.Роль == "Администратор");
            }
            else if (currentUser?.Роль == "Гость")
            {
                query = query.Where(r => r.IdПользователяNavigation.Роль == "Администратор");
            }

            _availableRecipes = query
                .Select(r => new AddRecipeItem
                {
                    IdРецепта = r.IdРецепта,
                    Название = r.Название,
                    Автор = r.IdПользователяNavigation.ИмяПользователя ?? "Неизвестно",
                    IsSelected = false
                })
                .ToList();

            RecipesList.ItemsSource = _availableRecipes;
        }

        private void ImageArea_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Title = "Выберите обложку",
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp",
            };

            if (openFileDialog.ShowDialog() == true)
            {
                LoadImageFromFile(openFileDialog.FileName);
            }
        }

        private void LoadImageFromFile(string path)
        {
            try
            {
                var fileInfo = new FileInfo(path);
                if (fileInfo.Length > 2 * 1024 * 1024)
                {
                    MessageBox.Show("Размер изображения не должен превышать 2MB", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _imageData = File.ReadAllBytes(path);
                _selectedImagePath = path;

                using (var ms = new MemoryStream(_imageData))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = ms;
                    bitmap.EndInit();
                    bitmap.Freeze();

                    CoverImage.Source = bitmap;
                    CoverImage.Visibility = Visibility.Visible;
                    NoCoverText.Visibility = Visibility.Collapsed;
                    RemoveCoverButton.Visibility = Visibility.Visible;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка");
                ClearImage();
            }
        }

        private void ClearImage()
        {
            _selectedImagePath = null;
            _imageData = null;

            CoverImage.Source = null;
            CoverImage.Visibility = Visibility.Collapsed;
            NoCoverText.Visibility = Visibility.Visible;
            RemoveCoverButton.Visibility = Visibility.Collapsed;
        }

        private void RemoveCoverButton_Click(object sender, RoutedEventArgs e)
        {
            ClearImage();
        }

        private void SearchRecipeTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SearchRecipeTextBox.Text))
            {
                RecipesList.ItemsSource = _availableRecipes;
            }
            else
            {
                string searchText = SearchRecipeTextBox.Text.ToLower();
                RecipesList.ItemsSource = _availableRecipes
                    .Where(r => r.Название.ToLower().Contains(searchText)).ToList();
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(BookNameTextBox.Text))
            {
                MessageBox.Show("Введите название книги", "Ошибка");
                BookNameTextBox.Focus();
                return;
            }

            string savedImageName = null;
            if (_imageData != null && !string.IsNullOrEmpty(_selectedImagePath))
            {
                savedImageName = SaveBookImageToAppFolder(_selectedImagePath);
            }

            var newBook = new КулинарныеКниги
            {
                IdПользователя = _currentUserId,
                НазваниеКниги = BookNameTextBox.Text,
                ОписаниеКниги = DescriptionTextBox.Text,
                ОбложкаКниги = savedImageName,
                ДатаСозданияКниги = DateTime.Now
            };

            _db.КулинарныеКнигиs.Add(newBook);
            _db.SaveChanges();

            AddSelectedRecipesToBook(newBook.IdКниги);

            BookAdded?.Invoke(this, newBook);
            this.Close();
        }

        private void AddSelectedRecipesToBook(int bookId)
        {
            var selectedItems = _availableRecipes.Where(x => x.IsSelected).ToList();
            if (!selectedItems.Any()) return;

            var selectedIds = selectedItems.Select(x => x.IdРецепта).ToList();

            var existingLinks = _db.РецептыВКнигахs
                .Where(rb => rb.IdКниги == bookId && selectedIds.Contains(rb.IdРецепта))
                .Select(rb => rb.IdРецепта)
                .ToList();

            foreach (var recipeId in selectedIds)
            {
                if (!existingLinks.Contains(recipeId))
                {
                    _db.РецептыВКнигахs.Add(new РецептыВКнигах
                    {
                        IdКниги = bookId,
                        IdРецепта = recipeId,
                        ДатаДобавления = DateTime.Now
                    });
                }
            }

            _db.SaveChanges();
        }

        private string SaveBookImageToAppFolder(string sourceFilePath)
        {
            try
            {
                string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "BookCovers");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                string fileName = $"book_{Guid.NewGuid():N}{Path.GetExtension(sourceFilePath)}";
                File.Copy(sourceFilePath, Path.Combine(folder, fileName), true);
                return fileName;
            }
            catch
            {
                return null;
            }
        }

        private void SelectAllCheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox checkBox)
            {
                bool isChecked = checkBox.IsChecked == true;
                _availableRecipes.ForEach(r => r.IsSelected = isChecked);
                RecipesList.Items.Refresh();
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e) => Close();

        protected override void OnClosed(EventArgs e)
        {
            _db?.Dispose();
            base.OnClosed(e);
        }

        public class AddRecipeItem
        {
            public int IdРецепта { get; set; }
            public string Название { get; set; }
            public string Автор { get; set; }
            public bool IsSelected { get; set; }
        }
    }
}