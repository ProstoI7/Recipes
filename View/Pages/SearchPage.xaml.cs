using Microsoft.EntityFrameworkCore;
using Recipes.Models;
using Recipes.View.Windows;
using Recipes.View.UserControls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Recipes.View.Pages
{
    public partial class SearchPage : Page
    {
        private readonly Рецепты2Context _db;
        private readonly int _currentUserId;
        private readonly string _currentUserRole;
        private List<int> _adminIds = new List<int>();

        public class TagItem
        {
            public Теги Тег { get; set; }
            public bool IsSelected { get; set; }
        }

        public SearchPage(int userId, string userRole)
        {
            InitializeComponent();
            _currentUserId = userId;
            _currentUserRole = userRole ?? "Гость";
            _db = new Рецепты2Context();

            LoadInitialData();

            PerformSearch();
        }

        private void LoadInitialData()
        {
            _adminIds = _db.Пользователиs
                .Where(u => u.Роль == "Администратор")
                .Select(a => a.IdПользователя)
                .ToList();

            var categories = _db.Категорииs.ToList();
            CategoryComboBox.Items.Clear();
            CategoryComboBox.Items.Add(new ComboBoxItem { Content = "Все категории", Tag = -1 });

            foreach (var cat in categories)
            {
                CategoryComboBox.Items.Add(new ComboBoxItem
                {
                    Content = cat.НазваниеКатегории,
                    Tag = cat.IdКатегории
                });
            }
            CategoryComboBox.SelectedIndex = 0;

            var tags = _db.Тегиs.OrderBy(t => t.НазваниеТега).ToList();
            TagsListBox.Items.Clear();
            foreach (var tag in tags)
            {
                TagsListBox.Items.Add(new TagItem { Тег = tag, IsSelected = false });
            }

            AttachEvents();
        }

        private void AttachEvents()
        {
            SearchTextBox.TextChanged += OnFilterChanged;
            MinTimeTextBox.TextChanged += OnFilterChanged;
            MaxTimeTextBox.TextChanged += OnFilterChanged;
            MinServingsTextBox.TextChanged += OnFilterChanged;
            MaxServingsTextBox.TextChanged += OnFilterChanged;

            CategoryComboBox.SelectionChanged += OnFilterChanged;
            DifficultyComboBox.SelectionChanged += OnFilterChanged;
        }

        private void OnFilterChanged(object sender, RoutedEventArgs e)
        {
            PerformSearch();
        }

         public void OnTagFilterChanged(object sender, RoutedEventArgs e)
        {
            PerformSearch();
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            SearchTextBox.Text = "";
            CategoryComboBox.SelectedIndex = 0;
            DifficultyComboBox.SelectedIndex = 0;
            MinTimeTextBox.Text = "";
            MaxTimeTextBox.Text = "";
            MinServingsTextBox.Text = "";
            MaxServingsTextBox.Text = "";

            foreach (TagItem item in TagsListBox.Items)
            {
                item.IsSelected = false;
            }
            TagsListBox.Items.Refresh();

            PerformSearch();
        }

        private void PerformSearch()
        {
            string searchText = SearchTextBox.Text?.ToLower().Trim() ?? "";
            int? minTime = ParseInt(MinTimeTextBox.Text);
            int? maxTime = ParseInt(MaxTimeTextBox.Text);
            int? minServings = ParseInt(MinServingsTextBox.Text);
            int? maxServings = ParseInt(MaxServingsTextBox.Text);

            string difficulty = null;
            if (DifficultyComboBox.SelectedItem is ComboBoxItem diffItem &&
                diffItem.Content?.ToString() != "Любая сложность")
            {
                difficulty = diffItem.Content.ToString();
            }

            int? categoryId = null;
            if (CategoryComboBox.SelectedItem is ComboBoxItem catItem && catItem.Tag is int val && val != -1)
            {
                categoryId = val;
            }

            var selectedTagIds = TagsListBox.Items.OfType<TagItem>()
                .Where(t => t.IsSelected)
                .Select(t => t.Тег.IdТега)
                .ToList();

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

            if (!string.IsNullOrEmpty(searchText))
            {
                query = query.Where(r => r.Название.Contains(searchText) ||
                                         (r.Описание != null && r.Описание.Contains(searchText)));
            }

            if (categoryId.HasValue)
                query = query.Where(r => r.IdКатегорииs.Any(c => c.IdКатегории == categoryId.Value));

            if (selectedTagIds.Any())
                query = query.Where(r => r.IdТегаs.Any(t => selectedTagIds.Contains(t.IdТега)));

            if (minTime.HasValue) query = query.Where(r => r.ВремяПриготовления >= minTime.Value);
            if (maxTime.HasValue) query = query.Where(r => r.ВремяПриготовления <= maxTime.Value);
            if (minServings.HasValue) query = query.Where(r => r.КоличествоПорций >= minServings.Value);
            if (maxServings.HasValue) query = query.Where(r => r.КоличествоПорций <= maxServings.Value);
            if (difficulty != null) query = query.Where(r => r.Сложность == difficulty);

            var results = query.ToList();
            DisplayResults(results);
        }

        private void DisplayResults(List<Рецепты> recipes)
        {
            ResultsPanel.Children.Clear();

            if (recipes.Count == 0)
            {
                NoResultsText.Text = "По вашему запросу ничего не найдено";
                NoResultsText.Visibility = Visibility.Visible;
                return;
            }

            NoResultsText.Visibility = Visibility.Collapsed;

            var header = new TextBlock
            {
                Text = $"Найдено рецептов: {recipes.Count}",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 10),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            ResultsPanel.Children.Add(header);

            foreach (var recipe in recipes)
            {
                var control = new RecipeControl
                {
                    DataContext = recipe,
                    Width = 250,
                    Height = 300,
                    Margin = new Thickness(5),
                    IsFavorite = _db.ИзбранныеРецептыs.Any(f => f.IdПользователя == _currentUserId && f.IdРецепта == recipe.IdРецепта)
                };

                control.RecipeClicked += (sender, clickedRecipe) =>
                {
                    OpenRecipeDetails(clickedRecipe.IdРецепта);
                };

                control.FavoriteToggled += (sender, clickedRecipe) =>
                {
                    ToggleFavorite(clickedRecipe, control);
                };

                ResultsPanel.Children.Add(control);
            }
        }

        private void OpenRecipeDetails(int recipeId)
        {
            var recipe = _db.Рецептыs
                .Include(r => r.IdПользователяNavigation)
                .Include(r => r.IdКатегорииs)
                .Include(r => r.IdТегаs)
                .FirstOrDefault(r => r.IdРецепта == recipeId);

            if (recipe == null) return;

            var window = new RecipeDetailsWindow(recipe, _currentUserId, _currentUserRole);

            window.ShowDialog();

            PerformSearch();
        }

        private void ToggleFavorite(Рецепты recipe, RecipeControl control)
        {
            var favorite = _db.ИзбранныеРецептыs.FirstOrDefault(f => f.IdПользователя == _currentUserId && f.IdРецепта == recipe.IdРецепта);

            if (favorite != null)
            {
                _db.ИзбранныеРецептыs.Remove(favorite);
                control.IsFavorite = false;
            }
            else
            {
                _db.ИзбранныеРецептыs.Add(new ИзбранныеРецепты
                {
                    IdПользователя = _currentUserId,
                    IdРецепта = recipe.IdРецепта,
                    ДатаДобавления = DateTime.Now
                });
                control.IsFavorite = true;
            }
            _db.SaveChanges();
        }

        private int? ParseInt(string text)
        {
            if (int.TryParse(text, out int result) && result >= 0) return result;
            return null;
        }

    }
}