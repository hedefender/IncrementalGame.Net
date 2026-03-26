using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using IncrementalGame.Net.Engine;
using IncrementalGame.Net.Models;

namespace IncrementalGame.Net
{
    public partial class MainWindow : Window
    {
        private GameEngine _engine;
        private DispatcherTimer _gameTimer;
        private DispatcherTimer _saveTimer;
        private bool _showOnlyNextUpgrade = true;

        public MainWindow()
        {
            InitializeComponent();
            _engine = new GameEngine();
            Loaded += MainWindow_Loaded;
            ContentRendered += MainWindow_ContentRendered;
            Closing += MainWindow_Closing;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await _engine.InitGameAsync();

            _engine.OnMoneyChanged = UpdateMoneyUI;
            _engine.OnBusinessPurchased = b => 
            {
                UpdateUI();
                SoundManager.PlaySound("Business.wav");
            };
            _engine.OnUpgradePurchased = u => 
            {
                UpdateUI();
                SoundManager.PlaySound("Upgrade.wav");
            };
            _engine.OnAchievementUnlocked = ShowAchievementNotification;
            
            BusinessesItemsControl.ItemsSource = _engine.Businesses;
            UpdateUpgradeList();
            RefreshAchievementList();

            // Initialize Sound Settings
            SoundManager.Volume = VolumeSlider.Value / 100.0;
            VolumeSlider.ValueChanged += (s, ev) => SoundManager.Volume = VolumeSlider.Value / 100.0;
            MuteButton.Click += (s, ev) => 
            {
                SoundManager.IsMuted = !SoundManager.IsMuted;
                MuteButton.Content = SoundManager.IsMuted ? "🔇" : "🔊";
            };

            _gameTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            _gameTimer.Tick += GameTimer_Tick;
            _gameTimer.Start();

            _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            _saveTimer.Tick += SaveTimer_Tick;
            _saveTimer.Start();
        }

        private async void ShowAchievementNotification(Achievement ach)
        {
            NotificationTitleText.Text = ach.Title;
            NotificationBorder.Visibility = Visibility.Visible;
            NotificationBorder.Opacity = 1;
            SoundManager.PlaySound("Achievement.wav");

            await Task.Delay(3000);

            // Simple fade out
            for (double i = 1.0; i >= 0; i -= 0.1)
            {
                NotificationBorder.Opacity = i;
                await Task.Delay(50);
            }
            NotificationBorder.Visibility = Visibility.Collapsed;
            RefreshAchievementList();
        }

        private void RefreshAchievementList()
        {
            // Locked -> Unlocked/Unaffirmed -> Affirmed
            var sorted = _engine.Achievements
                .OrderBy(a => a.IsAffirmed)
                .ThenByDescending(a => a.IsUnlocked)
                .ToList();
            
            AchievementsItemsControl.ItemsSource = null;
            AchievementsItemsControl.ItemsSource = sorted;

            Dispatcher.InvokeAsync(() => 
            {
                foreach (var item in CollectLogicalChildren<Label>(AchievementsItemsControl))
                {
                    if (item.Tag is Achievement ach)
                    {
                        if (item.Name == "AchReqProxy")
                        {
                            var bInfo = _engine.Businesses.FirstOrDefault(b => b.Model.Id == ach.BusinessId);
                            string desc = ach.BusinessId != null ? $"Requirement: Reach {ach.RequirementCount} {bInfo?.Model.Name}" : "Requirement: Global Milestone";
                            item.Content = desc;
                        }
                        if (item.Name == "AchEffectProxy")
                        {
                            var bInfo = _engine.Businesses.FirstOrDefault(b => b.Model.Id == ach.BusinessId);
                            string targetName = bInfo?.Model.Name ?? "Global";
                            
                            string effects = ach.PassiveBuffs != null && ach.PassiveBuffs.Any() 
                                ? string.Join(", ", ach.PassiveBuffs.Select(p => $"{targetName} x {p.BonusMultiplier:0.00}"))
                                : "No passive bonus";
                            item.Content = $"Effect: {effects}";
                        }
                        if (item.Name == "AchProgProxy")
                        {
                            var biz = _engine.Businesses.FirstOrDefault(b => b.Model.Id == ach.BusinessId);
                            double prog = ach.IsUnlocked ? 100 : (biz != null ? (biz.Model.Owned / ach.RequirementCount * 100) : 0);
                            item.Content = prog;
                        }
                        if (item.Name == "AchStatusProxy")
                        {
                            item.Content = ach.IsUnlocked ? (ach.IsAffirmed ? "Unlocked & Stored" : "Unlocked! Ready to Affirm") : "In Progress...";
                        }
                        if (item.Name == "AffirmVisProxy")
                        {
                            item.Content = (ach.IsUnlocked && !ach.IsAffirmed) ? Visibility.Visible : Visibility.Collapsed;
                        }
                    }
                }
            }, DispatcherPriority.Background);
        }

        private void AffirmAchievement_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is Achievement ach)
            {
                ach.IsAffirmed = true;
                RefreshAchievementList();
                _engine.SaveGameAsync();
            }
        }

        private void MainWindow_ContentRendered(object sender, EventArgs e)
        {
            UpdateUI();
            UpdateUpgradeList();
            RefreshAchievementList();
        }

        private void MainTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MainTabControl.SelectedItem is TabItem ti)
            {
                string header = ti.Header.ToString();
                if (header == "Businesses") UpdateUI();
                else if (header == "Upgrades") UpdateUpgradeList();
                else if (header == "Achievements") RefreshAchievementList();
                else if (header == "Revenue Analysis") RefreshStatusTab();
            }
        }

        private async void RefreshStatusTab()
        {
            var stats = await _engine.GetRevenueBreakdownAsync();
            RevenueAnalysisItemsControl.ItemsSource = stats;
        }

        private async void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            await _engine.SaveGameAsync();
        }

        private void GameTimer_Tick(object sender, EventArgs e)
        {
            _engine.Update();
            UpdateProgressBars();
        }

        private async void SaveTimer_Tick(object sender, EventArgs e)
        {
            await _engine.SaveGameAsync();
        }

        private void UpdateMoneyUI(double money)
        {
            MoneyTextBlock.Text = $"Money: ${FormatLargeNumber(money)}";
            RpsTextBlock.Text = $"Revenue/sec: ${FormatLargeNumber(_engine.GetRevenuePerSecond())}";
            UpdateButtonStates();
        }

        private void UpdateProgressBars()
        {
            // Simple approach to update specific elements without full MVVM for this rapid migration
            foreach (var item in CollectLogicalChildren<Label>(BusinessesItemsControl))
            {
                if (item.Name == "ProgProxy" && item.Tag is BusinessLogic bLogic)
                {
                    double prog = bLogic.GetProductionProgress();
                    // Find the sibling ProgressBar
                    if (item.Parent is StackPanel sp)
                    {
                        var pb = sp.Children.OfType<ProgressBar>().FirstOrDefault();
                        if (pb != null) pb.Value = prog;
                    }
                }
            }
        }

        private void UpdateUI()
        {
            UpdateMoneyUI(_engine.Money);

            // Allow UI to generate items first
            Dispatcher.InvokeAsync(() => 
            {
                var activeUpgrades = _engine.Upgrades.Where(u => u.IsPurchased == 1).ToList();
                int buyAmount = _engine.BuyMultiplier;

                foreach (var item in CollectLogicalChildren<Label>(BusinessesItemsControl))
                {
                    if (item.Tag is BusinessLogic bLogic)
                    {
                        int actualBuyAmount = buyAmount;
                        if (buyAmount == -1) actualBuyAmount = bLogic.GetMaxAffordable(_engine.Money);
                        if (actualBuyAmount < 1) actualBuyAmount = 1;

                        if (item.Name == "OwnedProxy")
                        {
                            item.Content = $"Owned: {bLogic.Model.Owned}";
                        }
                        if (item.Name == "RevProxy")
                        {
                            var unlockedAchievements = _engine.Achievements.Where(a => a.IsUnlocked).ToList();
                            item.Content = $"Revenue: ${FormatLargeNumber(bLogic.GetCurrentRevenue(activeUpgrades, unlockedAchievements))}";
                        }
                        if (item.Name == "BuyProxy")
                        {
                            double cost = bLogic.GetBulkCost(actualBuyAmount);
                            string label = buyAmount == -1 ? $"Buy Max ({actualBuyAmount})" : $"Buy x{actualBuyAmount}";
                            item.Content = $"{label}: ${FormatLargeNumber(cost)}";
                        }
                    }
                }

                UpdateButtonStates();
            }, DispatcherPriority.Background);
        }

        private void UpdateUpgradeList()
        {
            var upgrades = _showOnlyNextUpgrade ? _engine.GetNextUpgradesOnly() : _engine.GetAvailableUpgrades();
            UpgradesItemsControl.ItemsSource = upgrades.ToList();
            
            // Allow UI to generate items first
            Dispatcher.InvokeAsync(() => 
            {
                foreach (var item in CollectLogicalChildren<Label>(UpgradesItemsControl))
                {
                    if (item.Tag is Upgrade u)
                    {
                        if (item.Name == "TargetProxy")
                        {
                            string target = u.BusinessId == null ? "Target: Global Bonus!" : $"Target: Lvl {u.Required} req";
                            item.Content = target;
                        }
                        if (item.Name == "BuyUpgProxy")
                        {
                            item.Content = $"Buy: ${FormatLargeNumber(u.Cost)}";
                        }
                    }
                }
                UpdateButtonStates();
            }, DispatcherPriority.Background);
        }

        private void UpdateButtonStates()
        {
            foreach (var btn in CollectLogicalChildren<Button>(BusinessesItemsControl))
            {
                if (btn.Tag is BusinessLogic bLogic)
                {
                    int buyAmount = _engine.BuyMultiplier;
                    if (buyAmount == -1) buyAmount = bLogic.GetMaxAffordable(_engine.Money);
                    if (buyAmount < 1) buyAmount = 1;

                    double cost = bLogic.GetBulkCost(buyAmount);
                    btn.IsEnabled = _engine.Money >= cost;
                }
            }

            foreach (var btn in CollectLogicalChildren<Button>(UpgradesItemsControl))
            {
                if (btn.Tag is Upgrade u)
                {
                    bool reqMet = true;
                    if (u.BusinessId != null)
                    {
                        var bLogic = _engine.Businesses.FirstOrDefault(b => b.Model.Id == u.BusinessId);
                        if (bLogic != null && bLogic.Model.Owned < u.Required) reqMet = false;
                    }
                    btn.IsEnabled = _engine.Money >= u.Cost && reqMet;
                }
            }
        }

        private System.Collections.Generic.IEnumerable<T> CollectLogicalChildren<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent != null)
            {
                for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
                {
                    var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                    if (child is T t) yield return t;
                    foreach (var nextItem in CollectLogicalChildren<T>(child)) yield return nextItem;
                }
            }
        }

        private void BuyMultiplier_Checked(object sender, RoutedEventArgs e)
        {
            if (_engine == null) return;
            
            if (Buy1.IsChecked == true) _engine.BuyMultiplier = 1;
            else if (Buy10.IsChecked == true) _engine.BuyMultiplier = 10;
            else if (Buy100.IsChecked == true) _engine.BuyMultiplier = 100;
            else if (BuyMax.IsChecked == true) _engine.BuyMultiplier = -1;
            
            UpdateUI(); // Refresh costs on buttons
        }

        private void TestMultiplier_Checked(object sender, RoutedEventArgs e)
        {
            if (_engine == null) return;

            if (Test1.IsChecked == true) _engine.TestMultiplier = 1.0;
            else if (Test10.IsChecked == true) _engine.TestMultiplier = 1000.0;
            else if (Test100.IsChecked == true) _engine.TestMultiplier = 1000000.0;

            UpdateUI(); // Refresh RPS and Revenue displays
        }

        private async void BuyBusiness_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is BusinessLogic bLogic)
            {
                if (await _engine.BuyBusinessAsync(bLogic.Model.Id)) UpdateUI();
            }
        }

        private void BuyUpgrade_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is Upgrade u)
            {
                if (_engine.PurchaseUpgrade(u))
                {
                    UpdateUpgradeList();
                    UpdateUI();
                }
            }
        }

        private async void SaveGame_Click(object sender, RoutedEventArgs e)
        {
            await _engine.SaveGameAsync();
            MessageBox.Show("Game saved successfully!", "Save", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void FilterUpgrades_Click(object sender, RoutedEventArgs e)
        {
            _showOnlyNextUpgrade = FilterUpgradesToggle.IsChecked ?? false;
            FilterUpgradesToggle.Content = _showOnlyNextUpgrade ? "Show Next Only" : "Show All";
            UpdateUpgradeList();
        }

        private async void NewGame_Click(object sender, RoutedEventArgs e)
        {
            var res = MessageBox.Show("Are you sure you want to start a new game? Current progress will be lost!", "New Game", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res == MessageBoxResult.Yes)
            {
                await _engine.ResetGameAsync();
                UpdateUpgradeList();
                UpdateUI();
            }
        }

        private async void Exit_Click(object sender, RoutedEventArgs e)
        {
            await _engine.SaveGameAsync();
            Application.Current.Shutdown();
        }

        private string FormatLargeNumber(double value)
        {
            if (value < 1000000) return value.ToString("#,##0.00");

            string[] suffixes = { "", "", "M", "B", "T", "Qd", "Qt", "Sx", "Sp", "Oc", "No", "Dc", "Ud" };
            int exponent = (int)(Math.Log10(value) / 3);

            if (exponent >= suffixes.Length) return value.ToString("0.00e0");

            double shortValue = value / Math.Pow(10, exponent * 3);
            return $"{shortValue:0.00}{suffixes[exponent]}";
        }
    }
}