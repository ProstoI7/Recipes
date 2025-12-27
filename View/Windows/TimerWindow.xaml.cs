using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Recipes.View.Windows
{
    public partial class TimerWindow : Window
    {
        private static int _nextId = 1;
        private readonly int _id;

        private DispatcherTimer _timer;
        private TimeSpan _time;
        private bool _isRunning = false;
        private string _timerName;

        public event Action<object, int, string> TimerStarted;
        public event Action<object, int, string> TimerPaused;
        public event Action<object, int, string> TimerResumed;
        public event Action<object, int> TimerStopped;
        public event Action<object, int> TimerFinished;
        public event Action<object, int, string> TimeUpdated;
        public event Action<object, int, string> NameChanged;

        public TimerWindow()
        {
            InitializeComponent();
            _id = _nextId++;
            _timerName = $"Мой таймер {_id}";
            Title = _timerName;
            TitleTimerBox.Text = _timerName;

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += Timer_Tick;

            UpdateInternalTimeFromUI();
        }

        //public int TimerId => _id;
        //public string TimerName => _timerName;


        public string GetCurrentTime()
        {
            return $"{_time.Hours:00}:{_time.Minutes:00}:{_time.Seconds:00}";
        }

        private void UpdateInternalTimeFromUI()
        {
                int hours = SafeParse(HoursBox?.Text);
                int minutes = SafeParse(MinutesBox?.Text);
                int seconds = SafeParse(SecondsBox?.Text);

                _time = new TimeSpan(hours, minutes, seconds);
                UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            if (TimerDisplay != null)
            {
                TimerDisplay.Text = GetCurrentTime();
            }
            TimeUpdated?.Invoke(this, _id, GetCurrentTime());
        }


        public void StartTimer()
        {
            if (_isRunning) return;

            if (_time == TimeSpan.Zero)
            {
                UpdateInternalTimeFromUI();
            }

            if (_time > TimeSpan.Zero)
            {
                _isRunning = true;
                _timer.Start();
                SetInputsEnabled(false);

                TimerStarted?.Invoke(this, _id, GetCurrentTime());
            }
        }

        public void PauseTimer()
        {
            if (_isRunning)
            {
                _isRunning = false;
                _timer.Stop();
                TimerPaused?.Invoke(this, _id, GetCurrentTime());
            }
        }

        public void StopTimer()
        {
            _isRunning = false;
            _timer.Stop();

            UpdateInternalTimeFromUI();
            SetInputsEnabled(true);

            TimerStopped?.Invoke(this, _id);
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (_time > TimeSpan.Zero)
            {
                _time = _time.Subtract(TimeSpan.FromSeconds(1));
                UpdateDisplay();
            }

            if (_time == TimeSpan.Zero)
            {
                _timer.Stop();
                _isRunning = false;
                SetInputsEnabled(true);
                TimerFinished?.Invoke(this, _id);
            }
        }


        private void StartButton_Click(object sender, RoutedEventArgs e)
        {
            StartTimer();
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            PauseTimer();
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            StopTimer();
        }

        private void HandleTimeInputChanged()
        {
            if (!_isRunning)
            {
                UpdateInternalTimeFromUI();
            }
        }

        private void TitleTimerBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(TitleTimerBox.Text))
            {
                _timerName = TitleTimerBox.Text;
                NameChanged?.Invoke(this, _id, _timerName);
            }
        }
        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            foreach (char c in e.Text)
            {
                if (!char.IsDigit(c))
                {
                    e.Handled = true;
                    return;
                }
            }
        }

        private void TextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox != null)
            {
                Dispatcher.BeginInvoke(new Action(() => textBox.SelectAll()));
            }
        }

        private void ClampValue(TextBox textBox, int maxLimit)
        {
            if (textBox == null) return;

            if (int.TryParse(textBox.Text, out int result))
            {
                if (result > maxLimit)
                {
                    textBox.Text = maxLimit.ToString();
                    textBox.CaretIndex = textBox.Text.Length;
                }
            }
        }

        private void HoursBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ClampValue(sender as TextBox, 23);
            HandleTimeInputChanged();
        }

        private void MinutesBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ClampValue(sender as TextBox, 59);
            HandleTimeInputChanged();
        }

        private void SecondsBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ClampValue(sender as TextBox, 59);
            HandleTimeInputChanged();
        }


        private int SafeParse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            return int.TryParse(text, out int result) ? result : 0;
        }

        private void SetInputsEnabled(bool isEnabled)
        {
            if (HoursBox != null) HoursBox.IsEnabled = isEnabled;
            if (MinutesBox != null) MinutesBox.IsEnabled = isEnabled;
            if (SecondsBox != null) SecondsBox.IsEnabled = isEnabled;
        }

    }
}