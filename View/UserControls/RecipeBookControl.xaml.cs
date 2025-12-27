using Recipes.Models;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace Recipes.View.UserControls
{
    public partial class RecipeBoockControl : UserControl
    {
        public event EventHandler<КулинарныеКниги> BookClicked;

        public RecipeBoockControl()
        {
            InitializeComponent();
            this.DataContextChanged += OnDataContextChanged;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (DataContext is КулинарныеКниги book)
            {
                UpdateBookDisplay(book);
            }
        }

        private void UpdateBookDisplay(КулинарныеКниги book)
        {
            BookTitle.Text = book.НазваниеКниги;

            int count = book.РецептыВКнигахs?.Count ?? 0;
            RecipeCount.Text = $"{count} {GetRecipeWord(count)}";

            LoadBookCover(book.ОбложкаКниги);
        }

        private void LoadBookCover(string imageName)
        {
            if (string.IsNullOrEmpty(imageName))
            {
                ShowDefaultIcon();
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

                    BookImage.Source = bitmap;
                    BookImage.Visibility = Visibility.Visible;
                    NoImageText.Visibility = Visibility.Collapsed;
                }
                catch
                {
                    ShowDefaultIcon();
                }
            }
            else
            {
                ShowDefaultIcon();
            }
        }

        private void ShowDefaultIcon()
        {
            BookImage.Source = null;
            BookImage.Visibility = Visibility.Collapsed;
            NoImageText.Visibility = Visibility.Visible;
            NoImageText.Text = "📚";
        }

        private string GetRecipeWord(int count)
        {
            int lastDigit = count % 10;
            int lastTwoDigits = count % 100;

            if (lastDigit == 1 && lastTwoDigits != 11) return "рецепт";
            if (lastDigit >= 2 && lastDigit <= 4 && (lastTwoDigits < 10 || lastTwoDigits >= 20)) return "рецепта";
            return "рецептов";
        }

        private string FindFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;
            if (File.Exists(fileName)) return fileName;

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] paths = {
                Path.Combine(baseDir, "BookCovers", fileName),
                Path.Combine(baseDir, "Images", fileName),
                Path.Combine(baseDir, fileName),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), fileName)
            };

            foreach (var path in paths)
            {
                if (File.Exists(path)) return path;
            }
            return null;
        }

        private void OpenBookButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is КулинарныеКниги book)
            {
                BookClicked?.Invoke(this, book);
            }
        }
    }
}