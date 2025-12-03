using Kiseki.Models;
using System.Diagnostics;

namespace Kiseki.Services;

public class MemoryScanner : IDisposable {
    private nint _processHandle;
    private Process? _targetProcess;
    private bool _isDisposed;

    public bool IsAttached => _processHandle != nint.Zero && _targetProcess is { HasExited: false };
    public int? ProcessId => _targetProcess?.Id;

    // 战斗中角色数据结构
    // 结构体大小: 0x2490 (9360字节) - 每个槽位间隔
    // 数据布局: MaxHP(4) + CurHP(4) + MaxEP(2) + CurEP(2) + CP(2) = 14字节
    private const int BattleUnitSize = 0x2490;
    private const int BattleUnitDataBase = 0x2AAF90C;

    // 战斗外角色数据结构
    // 结构体大小: 0x3C (60字节)
    // 角色ID数组: 每个槽位4字节, 0xFF=空槽位
    private const int OutOfBattleCharIdArray = 0x2ECD0BC;
    private const int OutOfBattleUnitBase = 0x2ECD120;
    private const int OutOfBattleUnitSize = 0x3C;
    private const int OutOfBattleMaxSlots = 16;

    private static readonly Dictionary<int, string> CharacterNames = new() {
        [0] = "艾斯蒂尔",
        [1] = "约修亚",
        [2] = "雪拉扎德",
        [3] = "奥利维尔",
        [4] = "科洛丝",
        [5] = "阿加特",
        [6] = "缇坦",
        [7] = "金",
        [8] = "凯文",
        [9] = "亚妮拉丝",
        [10] = "乔丝特",
        [11] = "理查德",
        [12] = "穆拉",
        [13] = "尤利亚",
        [14] = "莉丝",
        [15] = "玲"
    };

    public bool AttachToProcess(string processName) {
        Detach();
        var processes = Process.GetProcessesByName(processName.Replace(".exe", ""));
        if (processes.Length == 0) return false;
        _targetProcess = processes[0];
        _processHandle = NativeMethods.OpenProcess(
            NativeMethods.PROCESS_VM_READ | NativeMethods.PROCESS_VM_WRITE |
            NativeMethods.PROCESS_VM_OPERATION | NativeMethods.PROCESS_QUERY_INFORMATION,
            false,
            _targetProcess.Id);
        return _processHandle != nint.Zero;
    }

    public void Detach() {
        if (_processHandle != nint.Zero) {
            NativeMethods.CloseHandle(_processHandle);
            _processHandle = nint.Zero;
        }
        _targetProcess = null;
    }

    public int ReadInt32(nint address) {
        if (!IsAttached) return 0;
        var buffer = new byte[4];
        if (!NativeMethods.ReadProcessMemory(_processHandle, address, buffer, 4, out _)) return 0;
        return BitConverter.ToInt32(buffer, 0);
    }

    public List<CharacterStats> GetAllBattleUnits() {
        var results = new List<CharacterStats>();
        if (!IsAttached) return results;
        for (var slot = 0; slot < 4; slot++) {
            var charId = ReadInt32((nint)(OutOfBattleCharIdArray + slot * 4));
            if (charId == 0xFF || charId < 0 || charId > 18) continue;
            var dataAddr = (nint)(BattleUnitDataBase + slot * BattleUnitSize);
            var stats = ReadUnitData(dataAddr);
            if (stats != null && stats.MaxHp > 0 && stats.CurHp > 0) {
                stats.Name = CharacterNames.GetValueOrDefault(charId, $"角色{charId}");
                stats.CharacterId = charId;
                stats.IsInBattle = true;
                results.Add(stats);
            }
        }
        return results;
    }

    public List<CharacterStats> GetAllOutOfBattleUnits() {
        var results = new List<CharacterStats>();
        if (!IsAttached) return results;
        for (var slot = 0; slot < OutOfBattleMaxSlots; slot++) {
            var charId = ReadInt32((nint)(OutOfBattleCharIdArray + slot * 4));
            if (charId == 0xFF || charId < 0 || charId > 18) continue;
            var dataAddr = (nint)(OutOfBattleUnitBase + charId * OutOfBattleUnitSize);
            var stats = ReadUnitData(dataAddr);
            if (stats != null && IsValidCharacterData(stats)) {
                stats.Name = CharacterNames.GetValueOrDefault(charId, $"角色{charId}");
                stats.CharacterId = charId;
                stats.IsInBattle = false;
                results.Add(stats);
            }
        }
        return results;
    }

    private CharacterStats? ReadUnitData(nint dataAddress) {
        var buffer = new byte[14];
        if (!NativeMethods.ReadProcessMemory(_processHandle, dataAddress, buffer, 14, out _))
            return null;
        return new CharacterStats {
            MemoryAddress = dataAddress,
            MaxHp = BitConverter.ToInt32(buffer, 0),
            CurHp = BitConverter.ToInt32(buffer, 4),
            MaxEp = BitConverter.ToInt16(buffer, 8),
            CurEp = BitConverter.ToInt16(buffer, 10),
            CurCp = BitConverter.ToInt16(buffer, 12)
        };
    }

    private static bool IsValidCharacterData(CharacterStats stats) {
        if (stats.MaxHp < 1000 || stats.MaxHp > 100000) return false;
        if (stats.CurHp <= 0 || stats.CurHp > stats.MaxHp) return false;
        if (stats.MaxEp < 0 || stats.MaxEp > 2000) return false;
        if (stats.CurEp < 0 || stats.CurEp > stats.MaxEp) return false;
        if (stats.CurCp < 0 || stats.CurCp > 200) return false;
        return true;
    }

    public bool WriteBattleUnitData(CharacterStats stats) {
        if (!IsAttached || stats.MemoryAddress == 0) return false;
        var buffer = new byte[14];
        BitConverter.GetBytes(stats.MaxHp).CopyTo(buffer, 0);
        BitConverter.GetBytes(stats.CurHp).CopyTo(buffer, 4);
        BitConverter.GetBytes((short)stats.MaxEp).CopyTo(buffer, 8);
        BitConverter.GetBytes((short)stats.CurEp).CopyTo(buffer, 10);
        BitConverter.GetBytes(stats.CurCp).CopyTo(buffer, 12);
        return NativeMethods.WriteProcessMemory(_processHandle, stats.MemoryAddress, buffer, 14, out _);
    }

    public bool WriteOutOfBattleData(CharacterStats stats) {
        if (!IsAttached || stats.MemoryAddress == 0) return false;
        var buffer = new byte[14];
        BitConverter.GetBytes(stats.MaxHp).CopyTo(buffer, 0);
        BitConverter.GetBytes(stats.CurHp).CopyTo(buffer, 4);
        BitConverter.GetBytes((short)stats.MaxEp).CopyTo(buffer, 8);
        BitConverter.GetBytes((short)stats.CurEp).CopyTo(buffer, 10);
        BitConverter.GetBytes(stats.CurCp).CopyTo(buffer, 12);
        return NativeMethods.WriteProcessMemory(_processHandle, stats.MemoryAddress, buffer, 14, out _);
    }

    public void Dispose() {
        if (_isDisposed) return;
        Detach();
        _isDisposed = true;
        GC.SuppressFinalize(this);
    }
}
