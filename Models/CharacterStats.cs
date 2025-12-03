using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Kiseki.Models;

public class CharacterStats : INotifyPropertyChanged {
    private string _name = string.Empty;
    private int _characterId;
    private int _maxHp;
    private int _curHp;
    private int _maxEp;
    private int _curEp;
    private short _curCp;
    private nint _memoryAddress;
    private bool _isLocked;
    private bool _isInBattle;

    public string Name {
        get => _name;
        set => SetField(ref _name, value);
    }

    public int CharacterId {
        get => _characterId;
        set => SetField(ref _characterId, value);
    }

    public int MaxHp {
        get => _maxHp;
        set => SetField(ref _maxHp, value);
    }

    public int CurHp {
        get => _curHp;
        set => SetField(ref _curHp, value);
    }

    public int MaxEp {
        get => _maxEp;
        set => SetField(ref _maxEp, value);
    }

    public int CurEp {
        get => _curEp;
        set => SetField(ref _curEp, value);
    }

    public short CurCp {
        get => _curCp;
        set => SetField(ref _curCp, value);
    }

    public nint MemoryAddress {
        get => _memoryAddress;
        set => SetField(ref _memoryAddress, value);
    }

    public bool IsLocked {
        get => _isLocked;
        set => SetField(ref _isLocked, value);
    }

    public bool IsInBattle {
        get => _isInBattle;
        set => SetField(ref _isInBattle, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null) {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null) {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
