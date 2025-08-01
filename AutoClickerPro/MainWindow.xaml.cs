using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AutoClickerPro
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        // Win32 API imports for mouse operations and cursor position
        [DllImport("user32.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.StdCall)]
        public static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint cButtons, uint dwExtraInfo);

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern bool SetCursorPos(int x, int y);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct INPUT
        {
            public uint type;
            public MOUSEINPUT mi;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        private const uint INPUT_MOUSE = 0;
        private const uint MOUSEEVENTF_MOVE = 0x0001;
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private const uint MOUSEEVENTF_ABSOLUTE = 0x8000;

        // Timer and state variables
        private DispatcherTimer clickTimer;
        private bool isClicking = false;
        private int clickCount = 0;
        private DateTime startTime;

        public MainWindow()
        {
            InitializeComponent();
            InitializeTimer();
            RegisterHotkeys();
            UpdateUI();
        }

        private void InitializeTimer()
        {
            clickTimer = new DispatcherTimer();
            clickTimer.Tick += ClickTimer_Tick;
        }

        private void RegisterHotkeys()
        {
            // Register global hotkeys
            KeyDown += MainWindow_KeyDown;

            // Make window focusable to receive key events
            Focusable = true;
            Focus();
        }

        private void MainWindow_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.F6:
                    StartStopClicking();
                    break;
                case Key.F7:
                    GetCurrentCursorPosition();
                    break;
                case Key.Escape:
                    EmergencyStop();
                    break;
            }
        }

        private void StartStopButton_Click(object sender, RoutedEventArgs e)
        {
            StartStopClicking();
        }

        private void StartStopClicking()
        {
            if (!isClicking)
            {
                StartClicking();
            }
            else
            {
                StopClicking();
            }
        }

        private void StartClicking()
        {
            if (!ValidateInputs())
                return;

            isClicking = true;
            clickCount = 0;
            startTime = DateTime.Now;

            // Get interval from textbox
            if (!int.TryParse(IntervalBox.Text, out int interval) || interval < 1)
            {
                MessageBox.Show("Please enter a valid interval (minimum 1ms)", "Invalid Interval",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            clickTimer.Interval = TimeSpan.FromMilliseconds(interval);
            clickTimer.Start();

            UpdateUI();
        }

        private void StopClicking()
        {
            isClicking = false;
            clickTimer.Stop();
            UpdateUI();
        }

        private void EmergencyStop()
        {
            StopClicking();
            MessageBox.Show("Emergency stop activated!", "Emergency Stop",
                           MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private bool ValidateInputs()
        {
            // Validate coordinates
            if (!int.TryParse(XCoordinateBox.Text, out int x) || x < 0)
            {
                MessageBox.Show("Please enter a valid X coordinate", "Invalid Input",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (!int.TryParse(YCoordinateBox.Text, out int y) || y < 0)
            {
                MessageBox.Show("Please enter a valid Y coordinate", "Invalid Input",
                               MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // Validate number of clicks if finite mode is selected
            if (FiniteClicksRadio.IsChecked == true)
            {
                if (!int.TryParse(NumberOfClicksBox.Text, out int clicks) || clicks < 1)
                {
                    MessageBox.Show("Please enter a valid number of clicks", "Invalid Input",
                                   MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }

            return true;
        }

        private void ClickTimer_Tick(object sender, EventArgs e)
        {
            PerformClick();
            clickCount++;

            // Check if we should stop (finite mode)
            if (FiniteClicksRadio.IsChecked == true)
            {
                if (int.TryParse(NumberOfClicksBox.Text, out int maxClicks) && clickCount >= maxClicks)
                {
                    StopClicking();
                    MessageBox.Show($"Completed {clickCount} clicks!", "Task Completed",
                                   MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }

            UpdateUI();
        }

        private void PerformClick()
        {
            if (!int.TryParse(XCoordinateBox.Text, out int x) || !int.TryParse(YCoordinateBox.Text, out int y))
                return;

            // Convert screen coordinates to absolute (0-65535)
            int screenWidth = (int)SystemParameters.PrimaryScreenWidth;
            int screenHeight = (int)SystemParameters.PrimaryScreenHeight;
            int absX = (int)(x * 65535 / screenWidth);
            int absY = (int)(y * 65535 / screenHeight);

            string clickType = ((ComboBoxItem)ClickTypeCombo.SelectedItem)?.Content?.ToString();

            if (clickType == "Left Click")
            {
                SendMouseInput(absX, absY, MOUSEEVENTF_LEFTDOWN | MOUSEEVENTF_ABSOLUTE);
                SendMouseInput(absX, absY, MOUSEEVENTF_LEFTUP | MOUSEEVENTF_ABSOLUTE);
            }
            else if (clickType == "Right Click")
            {
                SendMouseInput(absX, absY, MOUSEEVENTF_RIGHTDOWN | MOUSEEVENTF_ABSOLUTE);
                SendMouseInput(absX, absY, MOUSEEVENTF_RIGHTUP | MOUSEEVENTF_ABSOLUTE);
            }
            else if (clickType == "Double Click")
            {
                SendMouseInput(absX, absY, MOUSEEVENTF_LEFTDOWN | MOUSEEVENTF_ABSOLUTE);
                SendMouseInput(absX, absY, MOUSEEVENTF_LEFTUP | MOUSEEVENTF_ABSOLUTE);
                Task.Delay(10).Wait();
                SendMouseInput(absX, absY, MOUSEEVENTF_LEFTDOWN | MOUSEEVENTF_ABSOLUTE);
                SendMouseInput(absX, absY, MOUSEEVENTF_LEFTUP | MOUSEEVENTF_ABSOLUTE);
            }
        }

        private void SendMouseInput(int x, int y, uint flags)
        {
            INPUT[] inputs = new INPUT[1];
            inputs[0].type = INPUT_MOUSE;
            inputs[0].mi.dx = x;
            inputs[0].mi.dy = y;
            inputs[0].mi.mouseData = 0;
            inputs[0].mi.dwFlags = flags;
            inputs[0].mi.time = 0;
            inputs[0].mi.dwExtraInfo = IntPtr.Zero;
            SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        private void GetCursorPositionButton_Click(object sender, RoutedEventArgs e)
        {
            GetCurrentCursorPosition();
        }

        private void GetCurrentCursorPosition()
        {
            GetCursorPos(out POINT cursorPos);
            XCoordinateBox.Text = cursorPos.X.ToString();
            YCoordinateBox.Text = cursorPos.Y.ToString();
            UpdateUI();
        }

        private void UpdateUI()
        {
            // Update status
            StatusText.Text = isClicking ? "Running" : "Stopped";
            StatusText.Foreground = isClicking ? new SolidColorBrush(Colors.Green) : new SolidColorBrush(Colors.Red);

            // Update status indicator circle
            var statusPanel = StatusText.Parent as System.Windows.Controls.StackPanel;
            if (statusPanel != null)
            {
                var ellipse = statusPanel.Children[0] as System.Windows.Shapes.Ellipse;
                if (ellipse != null)
                {
                    ellipse.Fill = isClicking ? new SolidColorBrush(Colors.Green) : new SolidColorBrush(Colors.Red);
                }
            }

            // Update button
            StartStopButton.Content = isClicking ? "⏸ Stop Clicking" : "▶ Start Clicking";
            StartStopButton.Background = isClicking ?
                new SolidColorBrush(Color.FromRgb(231, 76, 60)) :
                new SolidColorBrush(Color.FromRgb(39, 174, 96));

            // Update click count
            ClickCountText.Text = $"{clickCount} clicks performed";

            // Update stats
            TotalClicksText.Text = clickCount.ToString();

            // Calculate click rate
            if (isClicking && clickCount > 0)
            {
                var elapsed = DateTime.Now - startTime;
                double rate = elapsed.TotalSeconds > 0 ? clickCount / elapsed.TotalSeconds : 0;
                ClickRateText.Text = $"{rate:F1}/sec";
            }
            else
            {
                if (int.TryParse(IntervalBox.Text, out int interval) && interval > 0)
                {
                    double rate = 1000.0 / interval;
                    ClickRateText.Text = $"{rate:F1}/sec";
                }
            }

            // Update target position
            TargetPositionText.Text = $"{XCoordinateBox.Text}, {YCoordinateBox.Text}";
        }

        protected override void OnClosed(EventArgs e)
        {
            // Clean up
            if (isClicking)
            {
                StopClicking();
            }
            base.OnClosed(e);
        }

        // Handle text changed events to update UI
        private void OnTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            UpdateUI();
        }

        // You can add these event handlers to the XAML if you want real-time updates
        private void XCoordinateBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            UpdateUI();
        }

        private void YCoordinateBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            UpdateUI();
        }

        private void IntervalBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            UpdateUI();
        }
    }
}