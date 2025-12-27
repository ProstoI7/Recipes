using Recipes.Models;
using System;
using System.Windows;
using System.Windows.Controls;

namespace Recipes.View.UserControls
{
    public partial class CategoryControl : UserControl
    {
        public event EventHandler<Категории> CategoryClicked;

        public CategoryControl()
        {
            InitializeComponent();
        }

        private void CategoryButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is Категории category)
            {
                CategoryClicked?.Invoke(this, category);
            }
        }
    }
}