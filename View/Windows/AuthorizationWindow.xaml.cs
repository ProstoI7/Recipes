using Microsoft.EntityFrameworkCore;
using Recipes.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace Recipes.View.Windows
{
    public partial class AuthorizationWindow : Window
    {
        private readonly Рецепты2Context _db;

        public AuthorizationWindow()
        { 
            InitializeComponent();
            _db = new Рецепты2Context();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            StartPanel.Visibility = Visibility.Hidden;
            LoginPanel.Visibility = Visibility.Visible;
            RegisterPanel.Visibility = Visibility.Hidden;
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            StartPanel.Visibility = Visibility.Hidden;
            LoginPanel.Visibility = Visibility.Hidden;
            RegisterPanel.Visibility = Visibility.Visible;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            StartPanel.Visibility = Visibility.Visible;
            LoginPanel.Visibility = Visibility.Hidden;
            RegisterPanel.Visibility = Visibility.Hidden;

            LoginBox.Text = null;
            PasswordBox.Password = null;
            RegNameBox.Text = null;
            RegLogBox.Text = null;
            RegPasswordBox.Password = null;
            Reg2PasswordBox.Password = null;
        }

        private async void EnterLoginButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LoginBox.Text))
            {
                MessageBox.Show("Введите логин", "Ошибка");
                return;
            }

            try
            {
                EnterLoginButton.IsEnabled = false;

                var user = await _db.Пользователиs
                    .FirstOrDefaultAsync(u => u.Логин == LoginBox.Text && u.Пароль == PasswordBox.Password);

                if (user != null)
                {
                    HomeWindow home = new HomeWindow(user);
                    home.Show();
                    Close();
                }
                else
                {
                    MessageBox.Show("Неверный логин или пароль", "Ошибка");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к БД: {ex.Message}", "Ошибка");
            }
            finally
            {
                EnterLoginButton.IsEnabled = true;
            }
        }

        private async void EnterRegButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(RegNameBox.Text) ||
                string.IsNullOrWhiteSpace(RegLogBox.Text) ||
                string.IsNullOrWhiteSpace(RegPasswordBox.Password))
            {
                MessageBox.Show("Заполните все поля", "Ошибка");
                return;
            }

            if (RegPasswordBox.Password != Reg2PasswordBox.Password)
            {
                MessageBox.Show("Пароли не совпадают", "Ошибка");
                return;
            }

            try
            {
                EnterRegButton.IsEnabled = false;

                var existingUser = await _db.Пользователиs
                    .FirstOrDefaultAsync(u => u.Логин == RegLogBox.Text);

                if (existingUser != null)
                {
                    MessageBox.Show("Такой логин уже существует", "Ошибка");
                    return;
                }

                var newUser = new Пользователи
                {
                    ИмяПользователя = RegNameBox.Text,
                    Логин = RegLogBox.Text,
                    Пароль = RegPasswordBox.Password,
                    Роль = "Пользователь",
                    ДатаРегистрации = DateTime.Now
                };

                _db.Пользователиs.Add(newUser);
                await _db.SaveChangesAsync();

                HomeWindow home = new HomeWindow(newUser);
                home.Show();
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка регистрации: {ex.Message}", "Ошибка");
            }
            finally
            {
                EnterRegButton.IsEnabled = true;
            }
        }

        private void GuestText_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (MessageBox.Show("Войти как гость? Вы сможете просматривать только базовые рецепты.",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                var guestUser = new Пользователи
                {
                    ИмяПользователя = "Гость",
                    Логин = "Guest",
                    Роль = "Гость",
                    IdПользователя = -1
                };
                HomeWindow home = new HomeWindow(guestUser);
                home.Show();
                Close();
            }
        }
    }
}