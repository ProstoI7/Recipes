using Recipes.Models;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Recipes.View.UserControls
{
    public partial class RecipeControl : UserControl
    {
        public event EventHandler<Рецепты> RecipeClicked;
        public event EventHandler<Рецепты> FavoriteToggled;

        public static readonly DependencyProperty IsFavoriteProperty =
            DependencyProperty.Register(nameof(IsFavorite), typeof(bool), typeof(RecipeControl),
                new PropertyMetadata(false, OnIsFavoriteChanged));

        public bool IsFavorite
        {
            get => (bool)GetValue(IsFavoriteProperty);
            set => SetValue(IsFavoriteProperty, value);
        }

        public RecipeControl()
        {
            InitializeComponent();
            this.DataContextChanged += OnDataContextChanged;
        }

        private static void OnIsFavoriteChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RecipeControl control)
            {
                control.UpdateFavoriteButton();
            }
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (DataContext is Рецепты recipe)
            {
                UpdateImage(recipe.ИзображениеРецепта);
                UpdateFavoriteButton();
            }
        }

        private void UpdateFavoriteButton()
        {
            if (FavoriteButton == null) return;

            if (IsFavorite)
            {
                FavoriteButton.Content = "★";
                FavoriteButton.Foreground = Brushes.Gold;
                FavoriteButton.ToolTip = "Удалить из избранного";
            }
            else
            {
                FavoriteButton.Content = "☆";
                FavoriteButton.Foreground = Brushes.Gray;
                FavoriteButton.ToolTip = "Добавить в избранное";
            }
        }

        private void UpdateImage(string imageName)
        {
            if (string.IsNullOrEmpty(imageName))
            {
                ShowDefaultImage();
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

                    RecipeImage.Source = bitmap;
                    RecipeImage.Visibility = Visibility.Visible;
                    NoImageText.Visibility = Visibility.Collapsed;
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
            if (NoImageText != null && RecipeImage != null)
            {
                NoImageText.Visibility = Visibility.Visible;
                RecipeImage.Visibility = Visibility.Collapsed;
                NoImageText.Text = "📷";
            }
        }

        private void FavoriteButton_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (DataContext is Рецепты recipe)
            {
                IsFavorite = !IsFavorite;
                FavoriteToggled?.Invoke(this, recipe);
            }
        }

        private void RecipeButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is Рецепты recipe)
            {
                RecipeClicked?.Invoke(this, recipe);
            }
        }
    }
}