using Kiseki.Models;
using Kiseki.Services;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Kiseki;

public partial class MainWindow : Window {
    private readonly MemoryScanner _scanner = new();
    private readonly ObservableCollection<CharacterStats> _characters = [];
    private readonly DispatcherTimer _refreshTimer = new();
    private readonly HashSet<int> _lockedCharacterIds = [];
    private const string TargetProcessName = "ed6_win3_DX9";

    public MainWindow() {
        InitializeComponent();
        CharacterList.ItemsSource = _characters;
        _refreshTimer.Interval = TimeSpan.FromMilliseconds(100);
        _refreshTimer.Tick += (_, _) => OnTimerTick();
        _refreshTimer.Start();
    }

    private void OnTimerTick() {
        if (!_scanner.IsAttached) {
            if (_scanner.AttachToProcess(TargetProcessName)) {
                OnProcessAttached();
            } else {
                OnProcessDetached();
            }
            return;
        }
        ReadAllCharacterData();
        WriteLockedValues();
    }

    private void ReadAllCharacterData() {
        var battleUnits = _scanner.GetAllBattleUnits();
        var outOfBattleUnits = _scanner.GetAllOutOfBattleUnits();
        var inBattle = battleUnits.Count > 0;
        var units = inBattle ? battleUnits : outOfBattleUnits;
        foreach (var unit in units) {
            var existing = _characters.FirstOrDefault(c => c.CharacterId == unit.CharacterId);
            if (existing != null) {
                existing.MemoryAddress = unit.MemoryAddress;
                existing.IsInBattle = unit.IsInBattle;
                if (!existing.IsLocked) {
                    existing.MaxHp = unit.MaxHp;
                    existing.CurHp = unit.CurHp;
                    existing.MaxEp = unit.MaxEp;
                    existing.CurEp = unit.CurEp;
                    existing.CurCp = unit.CurCp;
                }
                existing.Name = unit.Name;
                SyncLockState(existing);
            } else {
                unit.IsLocked = _lockedCharacterIds.Contains(unit.CharacterId);
                unit.PropertyChanged += OnCharacterPropertyChanged;
                _characters.Add(unit);
            }
        }
        var currentIds = units.Select(u => u.CharacterId).ToHashSet();
        var toRemove = _characters.Where(c => !currentIds.Contains(c.CharacterId)).ToList();
        foreach (var item in toRemove) {
            item.PropertyChanged -= OnCharacterPropertyChanged;
            _characters.Remove(item);
        }
        ProgressText.Text = _characters.Count > 0
            ? (inBattle ? "战斗中" : "战斗外")
            : "未检测到角色数据";
    }

    private void OnProcessAttached() {
        StatusIndicator.Fill = new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50));
        StatusText.Text = $"已连接 (PID: {_scanner.ProcessId})";
    }

    private void OnProcessDetached() {
        if (StatusText.Text == "未连接") return;
        _scanner.Detach();
        StatusIndicator.Fill = new SolidColorBrush(Color.FromRgb(0xE5, 0x39, 0x35));
        StatusText.Text = "未连接";
        ProgressText.Text = "等待游戏启动...";
        _characters.Clear();
    }

    private void MaxRowButton_Click(object sender, RoutedEventArgs e) {
        if (sender is not Button { DataContext: CharacterStats stats }) return;
        if (!_scanner.IsAttached) return;
        stats.CurHp = stats.MaxHp;
        stats.CurEp = stats.MaxEp;
        stats.CurCp = 200;
        WriteCharacterData(stats);
        ProgressText.Text = $"已回满 {stats.Name}";
    }

    private void MaxAllButton_Click(object sender, RoutedEventArgs e) {
        if (!_scanner.IsAttached) return;
        foreach (var character in _characters) {
            character.CurHp = character.MaxHp;
            character.CurEp = character.MaxEp;
            character.CurCp = 200;
            WriteCharacterData(character);
        }
        ProgressText.Text = $"已回满 {_characters.Count} 个角色";
    }

    private void LockAllButton_Click(object sender, RoutedEventArgs e) {
        var allLocked = _characters.All(c => c.IsLocked);
        foreach (var character in _characters) {
            character.IsLocked = !allLocked;
        }
        ProgressText.Text = allLocked ? "已全部解锁" : "已全部锁定";
    }

    private void OnCharacterPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) {
        if (e.PropertyName != nameof(CharacterStats.IsLocked)) return;
        if (sender is not CharacterStats stats) return;
        if (stats.IsLocked) {
            _lockedCharacterIds.Add(stats.CharacterId);
        } else {
            _lockedCharacterIds.Remove(stats.CharacterId);
        }
    }

    private void SyncLockState(CharacterStats stats) {
        var shouldBeLocked = _lockedCharacterIds.Contains(stats.CharacterId);
        if (stats.IsLocked != shouldBeLocked) {
            stats.IsLocked = shouldBeLocked;
        }
    }

    private void WriteLockedValues() {
        if (!_scanner.IsAttached) return;
        foreach (var character in _characters.Where(c => c.IsLocked)) {
            WriteCharacterData(character);
        }
    }

    private void WriteCharacterData(CharacterStats stats) {
        if (stats.IsInBattle) {
            _scanner.WriteBattleUnitData(stats);
        } else {
            _scanner.WriteOutOfBattleData(stats);
        }
    }

    protected override void OnClosed(EventArgs e) {
        _refreshTimer.Stop();
        _scanner.Dispose();
        base.OnClosed(e);
    }
}
