namespace MeetingRooms.Domain;

/// <summary>
/// 会議室（エンティティ）。名前や定員が変わっても、ID が同じなら同じ部屋。
/// </summary>
/// <remarks>
/// 部屋の登録は管理者が行う操作で、不正な値は「画面側で防ぐべき誤り」とみなし、例外にする。
/// </remarks>
public sealed class Room : Entity<RoomId>
{
    /// <summary>部屋名の最大文字数（UTF-16 のコード単位で数える。string.Length と同じ）。</summary>
    public const int MaxNameLength = 30;

    public Room(RoomId id, string name, int capacity)
        : base(id)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);

        Name = NormalizeName(name);
        Capacity = capacity;
    }

    /// <summary>部屋名（前後の空白は取り除いて保持する）。</summary>
    public string Name { get; private set; }

    /// <summary>定員（1人以上）。</summary>
    public int Capacity { get; private set; }

    /// <summary>部屋名を変える。ID は変わらないので、変更後も同じ部屋として扱われる。</summary>
    public void Rename(string newName) => Name = NormalizeName(newName);

    /// <summary>定員を変える（レイアウト変更など）。</summary>
    public void ChangeCapacity(int newCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(newCapacity, 1);
        Capacity = newCapacity;
    }

    private static string NormalizeName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var trimmed = name.Trim();
        if (trimmed.Length > MaxNameLength)
        {
            throw new ArgumentException(
                $"部屋名は{MaxNameLength}文字までです（指定：{trimmed.Length}文字）。", nameof(name));
        }

        return trimmed;
    }

    public override string ToString() => $"{Name}（定員{Capacity}名）";
}
