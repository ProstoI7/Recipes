using Microsoft.EntityFrameworkCore;
using Recipes.Models;
using Recipes.View.UserControls;
using Recipes.View.Windows;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Recipes.View.Pages
{
    public partial class RecipeBoocksPage : Page
    {
        private Рецепты2Context _db;
        private readonly int _currentUserId;
        private readonly string _currentUserRole;

        public RecipeBoocksPage(int userId, string userRole)
        {
            InitializeComponent();
            _currentUserId = userId;
            _currentUserRole = userRole ?? "Гость";
            _db = new Рецепты2Context();

            LoadUserBooks();
        }

        private void LoadUserBooks()
        {
            if (_db != null)
            {
                _db.Dispose();
            }
            _db = new Рецепты2Context();
            var userBooks = _db.КулинарныеКнигиs
                    .Where(b => b.IdПользователя == _currentUserId)
                    .Include(b => b.РецептыВКнигахs).ThenInclude(rb => rb.IdРецептаNavigation)
                    .OrderByDescending(b => b.ДатаСозданияКниги)
                    .ToList();

            UpdateBooksDisplay(userBooks);
        }

        private void UpdateBooksDisplay(List<КулинарныеКниги> books)
        {
            BooksPanel.Children.Clear();

            if (books.Count == 0)
            {
                NoBooksPanel.Visibility = Visibility.Visible;
                BooksCountText.Text = "0 книг";
                return;
            }

            NoBooksPanel.Visibility = Visibility.Collapsed;
            BooksCountText.Text = $"{books.Count} {GetBookDeclension(books.Count)}";

            foreach (var book in books)
            {
                var bookControl = new RecipeBoockControl
                {
                    DataContext = book,
                    Width = 250,
                    Height = 300,
                    Margin = new Thickness(10)
                };

                bookControl.BookClicked += (s, e) => OpenBookDetails(e.IdКниги);
                BooksPanel.Children.Add(bookControl);
            }
        }

        private void AddBookButton_Click(object sender, RoutedEventArgs e)
        {
            var addBookWindow = new AddBoockWindow(_currentUserId);
            addBookWindow.ShowDialog();
                LoadUserBooks();
            
        }

        private void OpenBookDetails(int bookId)
        {
            var fullBook = _db.КулинарныеКнигиs
                   .Include(b => b.РецептыВКнигахs).ThenInclude(rb => rb.IdРецептаNavigation)
                   .Include(b => b.IdПользователяNavigation)
                   .FirstOrDefault(b => b.IdКниги == bookId);

            if (fullBook == null) return;

            var bookDetailsWindow = new BookDetailsWindow(fullBook, _currentUserId, _currentUserRole);

            bookDetailsWindow.ShowDialog();

            LoadUserBooks();
        }

        private string GetBookDeclension(int count)
        {
            int lastDigit = count % 10;
            int lastTwoDigits = count % 100;

            if (lastDigit == 1 && lastTwoDigits != 11) return "книга";
            if (lastDigit >= 2 && lastDigit <= 4 && (lastTwoDigits < 10 || lastTwoDigits >= 20)) return "книги";
            return "книг";
        }
    }
}