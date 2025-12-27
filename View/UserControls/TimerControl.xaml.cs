using System;
using System.Windows;
using System.Windows.Controls;

namespace Recipes.View.UserControls
{
    public partial class TimerControl : UserControl
    {
        public event EventHandler<int> PauseTimer;
        public event EventHandler<int> ResumeTimer;
        public event EventHandler<int> StopTimer;

        public int TimerId { get; private set; }
        public bool IsRunning { get; private set; }

        public TimerControl(int timerId, string title, string time, bool isRunning)
        {
            InitializeComponent();
            TimerId = timerId;
            IsRunning = isRunning;

            NameTimer.Text = title;
            TimeTimer.Text = time;
            UpdateButtonState();
        }

        public void UpdateTime(string time, bool isRunning)
        {
            TimeTimer.Text = time;
            if (IsRunning != isRunning)
            {
                IsRunning = isRunning;
                UpdateButtonState();
            }
        }

        public void UpdateTitle(string title)
        {
            NameTimer.Text = title;
        }

        private void UpdateButtonState()
        {
            if (PauseTimerButton == null) return;

            if (IsRunning)
            {
                PauseTimerButton.Content = "⏸";
                PauseTimerButton.ToolTip = "Пауза";
            }
            else
            {
                PauseTimerButton.Content = "▶";
                PauseTimerButton.ToolTip = "Продолжить";
            }
        }

        private void PauseTimerButton_Click(object sender, RoutedEventArgs e)
        {
            if (IsRunning)
                PauseTimer?.Invoke(this, TimerId);
            else
                ResumeTimer?.Invoke(this, TimerId);
        }

        private void StopTimerButton_Click(object sender, RoutedEventArgs e)
        {
            StopTimer?.Invoke(this, TimerId);
        }
    }
}