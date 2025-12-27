using Microsoft.EntityFrameworkCore;
using Recipes.Models;
using Recipes.View.UserControls;
using Recipes.View.Windows;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Recipes.View.Pages
{
    public partial class HomePage : Page
    {
        private Рецепты2Context _db;
        private readonly int _currentUserId;
        private readonly string _currentUserRole;

        private List<Рецепты> _allRecipes = new List<Рецепты>();
        private List<Рецепты> _favoriteRecipes = new List<Рецепты>();
        private List<Категории> _categories = new List<Категории>();
        private List<int> _adminIds = new List<int>();

        private int _currentCategoryId = -1;
        private bool _isShowingFavorites = false;

        public HomePage(int userId, string userRole)
        {
            InitializeComponent();
            _currentUserId = userId;
            _currentUserRole = userRole;
            _db = new Рецепты2Context();

            if (_currentUserRole == "Гость")
            {
                FavoritesButton.Visibility = Visibility.Collapsed;
            }

            _adminIds = _db.Пользователиs
                .Where(u => u.Роль == "Администратор")
                .Select(a => a.IdПользователя)
                .ToList();

            _categories = _db.Категорииs.ToList();
            _categories.Insert(0, new Категории { IdКатегории = -1, НазваниеКатегории = "Все рецепты" });

            ReloadRecipesFromDb();
            ShowCategories();
        }

        private void ReloadRecipesFromDb()
        {
            if (_db != null) _db.Dispose();
            _db = new Рецепты2Context();
            var query = _db.Рецептыs
                .Include(r => r.IdПользователяNavigation)
                .Include(r => r.IdКатегорииs)
                .AsQueryable();

            if (_currentUserRole == "Пользователь")
            {
                query = query.Where(r => r.IdПользователя == _currentUserId || _adminIds.Contains(r.IdПользователя));
            }
            else if (_currentUserRole == "Гость")
            {
                query = query.Where(r => _adminIds.Contains(r.IdПользователя));
            }

            _allRecipes = query.ToList();

            if (_currentUserRole != "Гость")
            {
                LoadFavorites();
            }
        }

        private void LoadFavorites()
        {
            var favIds = _db.ИзбранныеРецептыs
                .Where(f => f.IdПользователя == _currentUserId)
                .Select(f => f.IdРецепта)
                .ToList();

            _favoriteRecipes = _allRecipes.Where(r => favIds.Contains(r.IdРецепта)).ToList();
        }


        private void CategoriesButton_Click(object sender, RoutedEventArgs e) => ShowCategories();

        private void ShowCategories()
        {
            _isShowingFavorites = false;
            CategoriesPanel.Children.Clear();
            RecipesPanel.Visibility = Visibility.Collapsed;
            CategoriesPanel.Visibility = Visibility.Visible;
            NoResultsText.Visibility = Visibility.Collapsed;

            foreach (var category in _categories)
            {
                var categoryControl = new CategoryControl
                {
                    DataContext = category,
                    Width = 180,
                    Height = 150,
                    Margin = new Thickness(10)
                };

                int count = (category.IdКатегории == -1)
                    ? _allRecipes.Count
                    : _allRecipes.Count(r => r.IdКатегорииs.Any(c => c.IdКатегории == category.IdКатегории));

                if (categoryControl.FindName("RecipeCountText") is TextBlock countText)
                {
                    countText.Text = $"({count} рецептов)";
                }

                categoryControl.CategoryClicked += (s, eArg) => ShowRecipesByCategory(eArg.IdКатегории);
                CategoriesPanel.Children.Add(categoryControl);
            }
        }

        private void ShowRecipesByCategory(int categoryId)
        {
            _isShowingFavorites = false;
            _currentCategoryId = categoryId;

            var filtered = (categoryId == -1)
                ? _allRecipes
                : _allRecipes.Where(r => r.IdКатегорииs.Any(c => c.IdКатегории == categoryId));

            string title = _categories.FirstOrDefault(c => c.IdКатегории == categoryId)?.НазваниеКатегории ?? "Рецепты";
            RenderRecipesList(filtered.ToList(), title);
        }


        private void FavoritesButton_Click(object sender, RoutedEventArgs e) => ShowFavorites();

        private void ShowFavorites()
        {
            _isShowingFavorites = true;
            LoadFavorites();
            RenderRecipesList(_favoriteRecipes, "⭐ Избранное");
        }


        private void RenderRecipesList(List<Рецепты> recipes, string title)
        {
            CategoriesPanel.Visibility = Visibility.Collapsed;
            RecipesPanel.Visibility = Visibility.Visible;
            RecipesPanel.Children.Clear();

            if (recipes.Count == 0)
            {
                NoResultsText.Visibility = Visibility.Visible;
                NoResultsText.Text = _isShowingFavorites ? "Нет избранных рецептов" : "Рецепты не найдены";
                return;
            }
            NoResultsText.Visibility = Visibility.Collapsed;

            var header = new TextBlock
            {
                Text = $"{title} ({recipes.Count})",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center
            };

            RecipesPanel.Children.Add(header);

            var wrapPanel = new WrapPanel 
            { 
                Orientation = Orientation.Horizontal, 
                HorizontalAlignment = HorizontalAlignment.Center 
            };

            foreach (var recipe in recipes)
            {
                var card = CreateRecipeControl(recipe);
                wrapPanel.Children.Add(card);
            }

            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = wrapPanel
            };
            RecipesPanel.Children.Add(scroll);
        }

        private RecipeControl CreateRecipeControl(Рецепты recipe)
        {
            var control = new RecipeControl
            {
                DataContext = recipe,
                Width = 250,
                Height = 300,
                Margin = new Thickness(10),
                IsFavorite = _favoriteRecipes.Any(f => f.IdРецепта == recipe.IdРецепта)
            };

            string owner = recipe.IdПользователяNavigation?.ИмяПользователя ?? "Неизвестно";
            if (recipe.IdПользователяNavigation?.Роль == "Администратор") owner += " (Админ)";
            control.ToolTip = $"Автор: {owner}";

            control.RecipeClicked += (s, e) => OpenRecipeDetails(e.IdРецепта);
            control.FavoriteToggled += (s, e) => ToggleFavorite(e);

            return control;
        }


        private void ToggleFavorite(Рецепты recipe)
        {
            var fav = _db.ИзбранныеРецептыs.FirstOrDefault(f => f.IdПользователя == _currentUserId && f.IdРецепта == recipe.IdРецепта);

            if (fav == null)
            {
                _db.ИзбранныеРецептыs.Add(new ИзбранныеРецепты { IdПользователя = _currentUserId, IdРецепта = recipe.IdРецепта, ДатаДобавления = DateTime.Now });
                _favoriteRecipes.Add(recipe);
            }
            else
            {
                _db.ИзбранныеРецептыs.Remove(fav);
                _favoriteRecipes.Remove(recipe);
            }

            _db.SaveChanges();

            if (_isShowingFavorites)
            {
                ShowFavorites();
            }
            else
            {
                ShowRecipesByCategory(_currentCategoryId);
            }
        }

        private void OpenRecipeDetails(int recipeId)
        {
            var recipe = _db.Рецептыs.Include(r => r.IdПользователяNavigation).FirstOrDefault(r => r.IdРецепта == recipeId);

            if (recipe == null) return;
            
            bool isAdmin = _currentUserRole == "Администратор";
            bool isOwner = recipe.IdПользователя == _currentUserId;
            bool isAuthorAdmin = _adminIds.Contains(recipe.IdПользователя);

            bool canView = isAdmin || isOwner || isAuthorAdmin;

            if (!canView)
            {
                MessageBox.Show("Нет доступа к этому рецепту.", "Ошибка");
                return;
            }

            var detailsWindow = new RecipeDetailsWindow(recipe, _currentUserId, _currentUserRole)
            {
                Owner = Application.Current.MainWindow
            };

            detailsWindow.ShowDialog();

            ReloadRecipesFromDb();

            if (_isShowingFavorites)
                ShowFavorites();
            else
                ShowRecipesByCategory(_currentCategoryId);
        }
    }
}