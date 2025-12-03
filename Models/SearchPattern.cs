namespace Kiseki.Models;

public class SearchPattern {
    public required int MaxHp { get; init; }
    public required int CurHp { get; init; }
    public required int MaxEp { get; init; }
    public required int CurEp { get; init; }
    public required string CharacterName { get; init; }
}

public class BattleSearchPattern {
    public required int CurHp { get; init; }
    public required int CurEp { get; init; }
    public required short CurCp { get; init; }
    public required string CharacterName { get; init; }
}
