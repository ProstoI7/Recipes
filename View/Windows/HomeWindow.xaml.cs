using Recipes.Models;
using Recipes.View.Pages;
using Recipes.View.UserControls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Threading;

namespace Recipes.View.Windows
{
    public partial class HomeWindow : Window
    {
        private bool _isMenuExpanded = false;

        private readonly Пользователи _currentUser;
        private readonly int _currentUserId;
        private readonly string _currentUserRole;

        private Dictionary<int, Timers> _activeTimers = new Dictionary<int, Timers>();
        private Dictionary<int, TimerControl> _timersControl = new Dictionary<int, TimerControl>();
        private DispatcherTimer _updateTimer;

        public HomeWindow(Пользователи user)
        {
            InitializeComponent();
            _currentUser = user;
            _currentUserId = user.IdПользователя;
            _currentUserRole = user.Роль;

            Title = $"Кулинарные рецепты - {user.ИмяПользователя}";

            if (_currentUserRole == "Администратор")
            {
                AdminBtnCompact.Visibility = Visibility.Visible;
                AdminBtnExpanded.Visibility = Visibility.Visible;
            }
            else
            {
                AdminBtnCompact.Visibility = Visibility.Collapsed;
                AdminBtnExpanded.Visibility = Visibility.Collapsed;
            }

            InitializedTimers();
            MainFrame.Content = new HomePage(_currentUserId, _currentUserRole);
        }


        private void ToggleMenuButton_Click(object sender, RoutedEventArgs e)
        {
            _isMenuExpanded = !_isMenuExpanded;
            if (_isMenuExpanded)
            {
                CompactMenu.Visibility = Visibility.Collapsed;
                ExpandedMenu.Visibility = Visibility.Visible;
            }
            else
            {
                CompactMenu.Visibility = Visibility.Visible;
                ExpandedMenu.Visibility = Visibility.Collapsed;
            }
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Content = new SearchPage(_currentUserId, _currentUserRole);
        }

        private void AddRecipeButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentUserRole == "Гость")
            {
                MessageBox.Show("Гости не могут добавлять рецепты", "Ошибка");
                return;
            }
            AddRecipeWindow addRecipe = new AddRecipeWindow(_currentUserId, _currentUserRole);
            addRecipe.ShowDialog();
        }

        private void HomeButton_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Content = new HomePage(_currentUserId, _currentUserRole);
        }

        private void BooksButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentUserRole == "Гость")
            {
                MessageBox.Show("Гости не могут пользоваться книгами", "Ошибка");
                return;
            }
            MainFrame.Content = new RecipeBoocksPage(_currentUserId, _currentUserRole);
        }

        private void TimerButton_Click(object sender, RoutedEventArgs e)
        {
            var timerWindow = new TimerWindow();
            timerWindow.Owner = this;
            timerWindow.WindowStyle = WindowStyle.ToolWindow;

            timerWindow.TimerStarted += (s, timerId, time) =>
            {
                _activeTimers[timerId] = new Timers
                {
                    Id = timerId,
                    Window = timerWindow,
                    CurrentTime = time,
                    IsRunning = true,
                    IsActive = true
                };
            };

            timerWindow.TimerPaused += (s, timerId, time) =>
            {
                if (_activeTimers.TryGetValue(timerId, out var timer))
                {
                    timer.IsRunning = false;
                    timer.CurrentTime = time;
                }
            };

            timerWindow.TimerResumed += (s, timerId, time) =>
            {
                if (_activeTimers.TryGetValue(timerId, out var timer))
                {
                    timer.IsRunning = true;
                    timer.CurrentTime = time;
                }
            };

            timerWindow.TimerStopped += (s, timerId) =>
            {
                if (_activeTimers.TryGetValue(timerId, out var timer))
                {
                    timer.IsActive = false;
                }
            };

            timerWindow.TimerFinished += (s, timerId) =>
            {
                if (_activeTimers.TryGetValue(timerId, out var timer))
                {
                    timer.IsActive = false;
                    timer.IsRunning = false;
                }
                Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Таймер #{timerId}: Время вышло!", "Таймер", MessageBoxButton.OK, MessageBoxImage.Information);
                });
            };

            timerWindow.TimeUpdated += (s, timerId, time) =>
            {
                if (_activeTimers.TryGetValue(timerId, out var timer))
                {
                    timer.CurrentTime = time;
                }
            };

            timerWindow.NameChanged += (s, timerId, newName) =>
            {
                if (_activeTimers.TryGetValue(timerId, out _) && _timersControl.TryGetValue(timerId, out var control))
                {
                    control.UpdateTitle(newName);
                }
            };

            timerWindow.Show();
        }

        private void InitializedTimers()
        {
            _updateTimer = new DispatcherTimer();
            _updateTimer.Interval = TimeSpan.FromMilliseconds(500);
            _updateTimer.Tick += UpdateTimers_Tick;
            _updateTimer.Start();
        }

        private void UpdateTimers_Tick(object sender, EventArgs e)
        {
            var inactiveIds = _activeTimers.Where(kvp => !kvp.Value.IsActive).Select(kvp => kvp.Key).ToList();
            foreach (var id in inactiveIds)
            {
                if (_timersControl.TryGetValue(id, out var control))
                {
                    TimersStackPanel.Children.Remove(control);
                    _timersControl.Remove(id);
                }
                _activeTimers.Remove(id);
            }

            foreach (var kvp in _activeTimers.Where(kvp => kvp.Value.IsActive))
            {
                var timerInfo = kvp.Value;

                if (_timersControl.TryGetValue(timerInfo.Id, out var control))
                {
                    control.UpdateTime(timerInfo.CurrentTime, timerInfo.IsRunning);
                }
                else
                {
                    CreateTimerControl(timerInfo);
                }
            }

            TimersPanel.Visibility = _activeTimers.Any(t => t.Value.IsActive) ? Visibility.Visible : Visibility.Collapsed;

        }


        private void CreateTimerControl(Timers timerInfo)
        {
            var timerControl = new TimerControl(timerInfo.Id,
                timerInfo.TimerName ?? $"Мой таймер {timerInfo.Id}",
                timerInfo.CurrentTime,
                timerInfo.IsRunning);

            timerControl.PauseTimer += (s, timerId) =>
            {
                if (_activeTimers.TryGetValue(timerId, out var info)) info.Window.PauseTimer();
            };

            timerControl.ResumeTimer += (s, timerId) =>
            {
                if (_activeTimers.TryGetValue(timerId, out var info)) info.Window.StartTimer();
            };

            timerControl.StopTimer += (s, timerId) =>
            {
                if (_activeTimers.TryGetValue(timerId, out var info))
                {
                    info.Window.StopTimer();
                    info.IsActive = false;
                }
            };

            _timersControl[timerInfo.Id] = timerControl;
            TimersStackPanel.Children.Add(timerControl);
        }


        private void AdminButton_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Content = new AdminsPanelPage();
        }
    }
}