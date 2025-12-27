using Recipes.Models;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.EntityFrameworkCore;

namespace Recipes.View.Windows
{
    public partial class BookDetailsWindow : Window
    {
        public event EventHandler<КулинарныеКниги> BookUpdated;
        public event EventHandler BookDeleted;

        private readonly Рецепты2Context _db;
        private readonly КулинарныеКниги _book;
        private readonly int _currentUserId;
        private readonly string _currentUserRole;

        public BookDetailsWindow(КулинарныеКниги bookInput, int userId, string userRole)
        {
            InitializeComponent();
            _db = new Рецепты2Context();
            _currentUserId = userId;
            _currentUserRole = userRole ?? "Гость";

            _book = _db.КулинарныеКнигиs.AsNoTracking()
                .FirstOrDefault(b => b.IdКниги == bookInput.IdКниги);

            if (_book == null)
            {
                MessageBox.Show("Книга не найдена", "Ошибка");
                Close();
                return;
            }

            LoadBookDetails();
            LoadRecipes();
        }

        private void LoadBookDetails()
        {
            BookTitleText.Text = _book.НазваниеКниги;
            BookDescriptionText.Text = _book.ОписаниеКниги ?? "Нет описания";

            LoadBookCover(_book.ОбложкаКниги);

            if (_book.IdПользователя != _currentUserId)
            {
                DeleteBookButton.Visibility = Visibility.Collapsed;
            }
        }

        private void LoadBookCover(string imageName)
        {
            if (string.IsNullOrEmpty(imageName))
            {
                ShowDefaultCover();
                return;
            }

            string path = FindFile(imageName);
            if (!string.IsNullOrEmpty(path))
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(path);
                    bitmap.EndInit();
                    bitmap.Freeze();

                    BookCoverImage.Source = bitmap;
                    BookCoverImage.Visibility = Visibility.Visible;
                    NoCoverText.Visibility = Visibility.Collapsed;
                }
                catch
                {
                    ShowDefaultCover();
                }
            }
            else
            {
                ShowDefaultCover();
            }
        }

        private string FindFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;
            if (File.Exists(fileName)) return fileName;

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] paths = {
                Path.Combine(baseDir, "BookCovers", fileName),
                Path.Combine(baseDir, fileName),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), fileName)
            };

            foreach (var path in paths)
            {
                if (File.Exists(path)) return path;
            }
            return null;
        }

        private void ShowDefaultCover()
        {
            BookCoverImage.Source = null;
            BookCoverImage.Visibility = Visibility.Collapsed;
            NoCoverText.Visibility = Visibility.Visible;
            NoCoverText.Text = "📚";
        }

        private void LoadRecipes()
        {
            var recipesInBook = _db.РецептыВКнигахs
                .Where(rb => rb.IdКниги == _book.IdКниги)
                .Include(rb => rb.IdРецептаNavigation)
                  .ThenInclude(r => r.IdПользователяNavigation)
                .Include(rb => rb.IdРецептаNavigation.IdКатегорииs)
                .AsNoTracking()
                .OrderBy(rb => rb.ДатаДобавления)
                .ToList();

            RecipesList.ItemsSource = recipesInBook;
            BookInfoText.Text = $"Создана: {_book.ДатаСозданияКниги:dd.MM.yyyy} | Рецептов: {recipesInBook.Count}";

            NoRecipesPanel.Visibility = recipesInBook.Any() ? Visibility.Collapsed : Visibility.Visible;
        }

        private void EditBookButton_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new EditBookWindow(_book, _currentUserId);

            editWindow.BookUpdated += (s, updatedBook) =>
            {
                _book.НазваниеКниги = updatedBook.НазваниеКниги;
                _book.ОписаниеКниги = updatedBook.ОписаниеКниги;
                _book.ОбложкаКниги = updatedBook.ОбложкаКниги;

                LoadBookDetails();
                LoadRecipes();

                BookUpdated?.Invoke(this, _book);
            };

            editWindow.BookDeleted += (s, args) =>
            {
                BookDeleted?.Invoke(this, EventArgs.Empty);
                DialogResult = true;
                Close();
            };

            editWindow.Owner = this;
            editWindow.ShowDialog();
        }

        private void DeleteBookButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                $"Вы уверены, что хотите удалить книгу \"{_book.НазваниеКниги}\"?\nЭто действие нельзя отменить!",
                "Удаление", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            using (var deleteContext = new Рецепты2Context())
            {
                var bookToDelete = deleteContext.КулинарныеКнигиs
                    .FirstOrDefault(b => b.IdКниги == _book.IdКниги);

                if (bookToDelete != null)
                {
                    var links = deleteContext.РецептыВКнигахs.Where(rb => rb.IdКниги == _book.IdКниги);
                    deleteContext.РецептыВКнигахs.RemoveRange(links);

                    deleteContext.КулинарныеКнигиs.Remove(bookToDelete);
                    deleteContext.SaveChanges();

                    BookDeleted?.Invoke(this, EventArgs.Empty);
                    DialogResult = true;
                    Close();
                }
            }
        }

        private void OpenRecipeButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int recipeId)
            {
                using (var tempContext = new Рецепты2Context())
                {
                    var recipe = tempContext.Рецептыs
                        .Include(r => r.IdПользователяNavigation)
                        .AsNoTracking()
                        .FirstOrDefault(r => r.IdРецепта == recipeId);

                    if (recipe != null)
                    {
                        var recipeWindow = new RecipeDetailsWindow(recipe, _currentUserId, _currentUserRole)
                        {
                            Owner = this
                        };
                        recipeWindow.ShowDialog();
                    }
                }
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            _db?.Dispose();
            base.OnClosed(e);
        }
    }
}