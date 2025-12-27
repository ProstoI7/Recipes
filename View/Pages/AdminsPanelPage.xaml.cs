using Microsoft.EntityFrameworkCore;
using Recipes.Models;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
namespace Recipes.View.Pages
{
    public partial class AdminsPanelPage : Page
    {
        public AdminsPanelPage()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            using (var context = new Рецепты2Context())
            {
                ComboIngrBad.ItemsSource = context.Ингредиентыs.OrderBy(i => i.НазваниеИнгредиента).ToList();
                ComboIngrGood.ItemsSource = context.Ингредиентыs.OrderBy(i => i.НазваниеИнгредиента).ToList();

                ComboCatBad.ItemsSource = context.Категорииs.OrderBy(c => c.НазваниеКатегории).ToList();
                ComboCatGood.ItemsSource = context.Категорииs.OrderBy(c => c.НазваниеКатегории).ToList();

                var tags = context.Тегиs.OrderBy(t => t.НазваниеТега).ToList();
                ComboTagBad.ItemsSource = tags;
                ComboTagGood.ItemsSource = tags;
            }
        }

        private void MergeIngredients_Click(object sender, RoutedEventArgs e)
        {
            var badItem = ComboIngrBad.SelectedItem as Ингредиенты;
            var goodItem = ComboIngrGood.SelectedItem as Ингредиенты;

            if (badItem == null || goodItem == null)
            {
                MessageBox.Show("Выберите оба ингредиента!");
                return;
            }

            if (badItem.IdИнгредиента == goodItem.IdИнгредиента)
            {
                MessageBox.Show("Нельзя объединить ингредиент сам с собой!");
                return;
            }

            if (MessageBox.Show($"Вы уверены, что хотите удалить '{badItem.НазваниеИнгредиента}' и перенести всё в '{goodItem.НазваниеИнгредиента}'?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.No)
            {
                return;
            }

            try
            {
                using (var context = new Рецепты2Context())
                {
                    var linksToUpdate = context.ИнгредиентыРецептаs
                                               .Where(x => x.IdИнгредиента == badItem.IdИнгредиента)
                                               .ToList();

                    foreach (var link in linksToUpdate)
                    {
                        var exists = context.ИнгредиентыРецептаs
                                            .Any(x => x.IdРецепта == link.IdРецепта && x.IdИнгредиента == goodItem.IdИнгредиента);

                        if (exists)
                        {
                            context.ИнгредиентыРецептаs.Remove(link);
                        }
                        else
                        {
                            link.IdИнгредиента = goodItem.IdИнгредиента;
                        }
                    }

                    var itemToDelete = context.Ингредиентыs.Find(badItem.IdИнгредиента);
                    if (itemToDelete != null)
                        context.Ингредиентыs.Remove(itemToDelete);

                    context.SaveChanges();
                    MessageBox.Show("Успешно объединено!");
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка БД: {ex.Message}\n\nВозможно, у таблицы ИнгредиентыРецепта другое название в Context (проверьте окончание 's').");
            }
        }

        private void MergeCategories_Click(object sender, RoutedEventArgs e)
        {
            var badCat = ComboCatBad.SelectedItem as Категории;
            var goodCat = ComboCatGood.SelectedItem as Категории;

            if (badCat == null || goodCat == null || badCat.IdКатегории == goodCat.IdКатегории)
            {
                MessageBox.Show("Выберите корректные категории (разные)!");
                return;
            }

            if (MessageBox.Show($"Удалить '{badCat.НазваниеКатегории}' и объединить с '{goodCat.НазваниеКатегории}'?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.No)
            {
                return;
            }

            try
            {
                using (var context = new Рецепты2Context())
                {
                    var badCatDb = context.Категорииs
                        .Include(c => c.IdРецептаs)
                        .FirstOrDefault(c => c.IdКатегории == badCat.IdКатегории);

                    var goodCatDb = context.Категорииs
                        .Include(c => c.IdРецептаs)
                        .FirstOrDefault(c => c.IdКатегории == goodCat.IdКатегории);

                    if (badCatDb == null || goodCatDb == null) return;

                    foreach (var recipe in badCatDb.IdРецептаs.ToList())
                    {
                        badCatDb.IdРецептаs.Remove(recipe);
                        bool alreadyExists = goodCatDb.IdРецептаs.Any(r => r.IdРецепта == recipe.IdРецепта);

                        if (!alreadyExists)
                        {
                            goodCatDb.IdРецептаs.Add(recipe);
                        }
                    }

                    context.Категорииs.Remove(badCatDb);

                    context.SaveChanges();
                    MessageBox.Show("Категории успешно объединены!");
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }
        private void MergeTags_Click(object sender, RoutedEventArgs e)
        {
            var badTag = ComboTagBad.SelectedItem as Теги;
            var goodTag = ComboTagGood.SelectedItem as Теги;

            if (badTag == null || goodTag == null || badTag.IdТега == goodTag.IdТега)
            {
                MessageBox.Show("Выберите разные теги!");
                return;
            }

            if (MessageBox.Show($"Удалить '{badTag.НазваниеТега}' и заменить на '{goodTag.НазваниеТега}'?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.No)
            {
                return;
            }

            try
            {
                using (var context = new Рецепты2Context())
                {
                    var badTagFromDb = context.Тегиs
                        .Include(t => t.IdРецептаs)
                        .FirstOrDefault(t => t.IdТега == badTag.IdТега);

                    var goodTagFromDb = context.Тегиs
                        .Include(t => t.IdРецептаs)
                        .FirstOrDefault(t => t.IdТега == goodTag.IdТега);

                    if (badTagFromDb == null || goodTagFromDb == null) return;

                    foreach (var recipe in badTagFromDb.IdРецептаs.ToList())
                    {
                        badTagFromDb.IdРецептаs.Remove(recipe);

                        if (!goodTagFromDb.IdРецептаs.Any(r => r.IdРецепта == recipe.IdРецепта))
                        {
                            goodTagFromDb.IdРецептаs.Add(recipe);
                        }
                    }

                    context.Тегиs.Remove(badTagFromDb);

                    context.SaveChanges();

                    MessageBox.Show("Теги объединены!");
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}\n{ex.InnerException?.Message}");
            }
        }
    }
}