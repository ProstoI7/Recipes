using Recipes.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.EntityFrameworkCore;

namespace Recipes.View.Windows
{
    public partial class EditBookWindow : Window
    {
        public event EventHandler<КулинарныеКниги> BookUpdated;
        public event EventHandler BookDeleted;

        private readonly Рецепты2Context _db;
        private readonly int _currentUserId;
        private readonly int _bookId;
        private КулинарныеКниги _book;

        private List<EditRecipeItem> _recipeItems = new List<EditRecipeItem>();

        private string _selectedCoverPath = null;
        private byte[] _coverImageData = null;
        private string _originalCoverPath = null;

        public EditBookWindow(КулинарныеКниги bookInput, int userId)
        {
            InitializeComponent();

            _db = new Рецепты2Context();
            _currentUserId = userId;
            _bookId = bookInput.IdКниги;

            _book = _db.КулинарныеКнигиs.FirstOrDefault(b => b.IdКниги == _bookId);

            if (_book == null)
            {
                MessageBox.Show("Книга не найдена", "Ошибка");
                Close();
                return;
            }

            _originalCoverPath = _book.ОбложкаКниги;

            LoadBookData();
            LoadAvailableRecipes();
            LoadBookCover();
        }

        private void LoadBookData()
        {
            BookNameTextBox.Text = _book.НазваниеКниги;
            DescriptionTextBox.Text = _book.ОписаниеКниги;
        }

        private void LoadAvailableRecipes()
        {
            var currentRecipeIds = _db.РецептыВКнигахs
                .AsNoTracking()
                .Where(rb => rb.IdКниги == _bookId)
                .Select(rb => rb.IdРецепта)
                .ToList();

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

            _recipeItems = query.Select(r => new EditRecipeItem
            {
                IdРецепта = r.IdРецепта,
                Название = r.Название,
                Автор = r.IdПользователяNavigation.ИмяПользователя ?? "Неизвестно",
                IsSelected = currentRecipeIds.Contains(r.IdРецепта)
            }).ToList();

            RecipesList.ItemsSource = _recipeItems;
        }

        private void LoadBookCover()
        {
            if (!string.IsNullOrEmpty(_book.ОбложкаКниги))
            {
                string path = FindCoverFile(_book.ОбложкаКниги);
                if (!string.IsNullOrEmpty(path))
                {
                    LoadImagePreview(path);
                }
                else
                {
                    ShowDefaultCover();
                }
            }
        }

        private void LoadImagePreview(string path)
        {
            try
            {
                byte[] data = File.ReadAllBytes(path);
                using (var ms = new MemoryStream(data))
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
                    RemoveCoverBtn.Visibility = Visibility.Visible;
                }

                if (_selectedCoverPath == path)
                    _coverImageData = data;
            }
            catch
            {
                ShowDefaultCover();
            }
        }

        private string FindCoverFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;
            if (File.Exists(fileName)) return fileName;

            var paths = new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "BookCovers", fileName),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName)
            };

            return paths.FirstOrDefault(File.Exists);
        }

        private void SelectCoverButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Выберите обложку",
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp"
            };

            if (dlg.ShowDialog() == true)
            {
                _selectedCoverPath = dlg.FileName;
                _coverImageData = File.ReadAllBytes(_selectedCoverPath);

                if (_coverImageData.Length > 2 * 1024 * 1024)
                {
                    MessageBox.Show("Размер файла > 2MB!", "Ошибка");
                    _selectedCoverPath = null;
                    _coverImageData = null;
                    return;
                }

                LoadImagePreview(_selectedCoverPath);
            }
        }

        private void RemoveCoverButton_Click(object sender, RoutedEventArgs e)
        {
            _selectedCoverPath = null;
            _coverImageData = null;
            _originalCoverPath = null;
            ShowDefaultCover();
        }

        private void ShowDefaultCover()
        {
            CoverImage.Source = null;

            CoverImage.Visibility = Visibility.Collapsed;
            NoCoverText.Visibility = Visibility.Visible;
            RemoveCoverBtn.Visibility = Visibility.Collapsed;
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SearchTextBox.Text))
            {
                RecipesList.ItemsSource = _recipeItems;
            }
            else
            {
                string txt = SearchTextBox.Text.ToLower();
                RecipesList.ItemsSource = _recipeItems
                    .Where(r => r.Название.ToLower().Contains(txt)).ToList();
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(BookNameTextBox.Text))
            {
                MessageBox.Show("Введите название книги", "Ошибка");
                return;
            }

            _book.НазваниеКниги = BookNameTextBox.Text;
            _book.ОписаниеКниги = DescriptionTextBox.Text;

            if (_coverImageData != null && !string.IsNullOrEmpty(_selectedCoverPath))
            {
                string newFileName = SaveCoverToAppFolder(_selectedCoverPath);
                if (newFileName != null) _book.ОбложкаКниги = newFileName;
            }
            else if (_originalCoverPath == null && _selectedCoverPath == null)
            {
                _book.ОбложкаКниги = null;
            }

            UpdateRecipesInBook();

            _db.SaveChanges();

            BookUpdated?.Invoke(this, _book);
            Close();
        }

        private void UpdateRecipesInBook()
        {
            var selectedIds = _recipeItems.Where(r => r.IsSelected).Select(r => r.IdРецепта).ToList();

            var currentLinks = _db.РецептыВКнигахs.Where(rb => rb.IdКниги == _bookId).ToList();
            var currentIds = currentLinks.Select(rb => rb.IdРецепта).ToList();

            var toAdd = selectedIds.Except(currentIds).ToList();
            var toRemove = currentLinks.Where(rb => !selectedIds.Contains(rb.IdРецепта)).ToList();

            foreach (var id in toAdd)
            {
                _db.РецептыВКнигахs.Add(new РецептыВКнигах
                {
                    IdКниги = _bookId,
                    IdРецепта = id,
                    ДатаДобавления = DateTime.Now
                });
            }

            if (toRemove.Any())
            {
                _db.РецептыВКнигахs.RemoveRange(toRemove);
            }
        }

        private string SaveCoverToAppFolder(string sourcePath)
        {
            try
            {
                string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "BookCovers");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                string ext = Path.GetExtension(sourcePath);
                string name = $"cover_{Guid.NewGuid():N}{ext}";
                File.Copy(sourcePath, Path.Combine(folder, name), true);
                return name;
            }
            catch
            {
                return null;
            }
        }

        private void DeleteBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Удалить книгу? Это действие необратимо.", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                var links = _db.РецептыВКнигахs.Where(rb => rb.IdКниги == _bookId);
                _db.РецептыВКнигахs.RemoveRange(links);
                _db.КулинарныеКнигиs.Remove(_book);
                _db.SaveChanges();

                BookDeleted?.Invoke(this, EventArgs.Empty);
                Close();
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e) => Close();

        protected override void OnClosed(EventArgs e)
        {
            _db?.Dispose();
            base.OnClosed(e);
        }

        public class EditRecipeItem
        {
            public int IdРецепта { get; set; }
            public string Название { get; set; }
            public string Автор { get; set; }
            public bool IsSelected { get; set; }
        }

        private void CoverBorder_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Выберите обложку",
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp"
            };

            if (dlg.ShowDialog() == true)
            {
                string path = dlg.FileName;

                var fileInfo = new FileInfo(path);
                if (fileInfo.Length > 2 * 1024 * 1024)
                {
                    MessageBox.Show("Размер файла > 2MB!", "Ошибка");
                    return;
                }

                _selectedCoverPath = path;
                _coverImageData = File.ReadAllBytes(path);

                LoadImagePreview(path);
            }
        }

        private void RemoveCoverBtn_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;

            _selectedCoverPath = null;
            _coverImageData = null;
            _originalCoverPath = null;

            ShowDefaultCover();
        }
    }
}