namespace MeetingRooms.Domain;

/// <summary>
/// 予約（エンティティ）。時間帯を変えても、ID が同じなら同じ予約。
/// </summary>
/// <remarks>
/// - 部屋は Room オブジェクトではなく RoomId で持つ（ID 参照）。理由は Step 03 の解説を参照。
/// - コンストラクターは private。新しい予約は Create からしか作れず、作成時のルール違反は必ず弾かれる。
/// - 状態遷移（仮予約→確定→キャンセル）は Step 04、同じ部屋の重なり禁止は Step 05 で扱う。
/// </remarks>
public sealed class Reservation : Entity<ReservationId>
{
    /// <summary>件名の最大文字数（UTF-16 のコード単位で数える。string.Length と同じ）。</summary>
    public const int MaxTitleLength = 50;

    private Reservation(ReservationId id, RoomId roomId, TimeSlot slot, string title)
        : base(id)
    {
        RoomId = roomId;
        Slot = slot;
        Title = title;
    }

    /// <summary>予約した部屋の ID。</summary>
    public RoomId RoomId { get; }

    /// <summary>予約の時間帯。</summary>
    public TimeSlot Slot { get; private set; }

    /// <summary>件名（前後の空白は取り除いて保持する）。</summary>
    public string Title { get; }

    /// <summary>
    /// 予約を新しく作る前に、入力がルールを満たすかを調べる。違反がなければ空の一覧。
    /// 画面はこれを先に呼んで、違反をまとめて表示できる。
    /// </summary>
    public static IReadOnlyList<ReservationRuleViolation> Validate(
        TimeSlot slot, string? title, ReservationPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(slot);
        ArgumentNullException.ThrowIfNull(policy);

        List<ReservationRuleViolation> violations = [];

        var trimmed = title?.Trim() ?? "";
        if (trimmed.Length == 0)
        {
            violations.Add(new TitleRequired());
        }
        else if (trimmed.Length > MaxTitleLength)
        {
            violations.Add(new TitleTooLong(trimmed.Length, MaxTitleLength));
        }

        violations.AddRange(policy.Check(slot));
        return violations;
    }

    /// <summary>
    /// 予約を新しく作る。ルール違反があれば ReservationRuleException を投げる。
    /// </summary>
    /// <remarks>
    /// ID は外から受け取る。生成方法（Guid v7、DB の採番など）を呼び出し側が決められ、テストでは固定の ID を渡せる。
    /// </remarks>
    public static Reservation Create(
        ReservationId id, RoomId roomId, TimeSlot slot, string title, ReservationPolicy policy)
    {
        var violations = Validate(slot, title, policy);
        if (violations.Count > 0)
        {
            throw new ReservationRuleException(violations);
        }

        return new Reservation(id, roomId, slot, title.Trim());
    }

    /// <summary>
    /// 時間帯を変更する。新しい時間帯にも予約ルールを適用する。
    /// </summary>
    public void Reschedule(TimeSlot newSlot, ReservationPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(newSlot);
        ArgumentNullException.ThrowIfNull(policy);

        var violations = policy.Check(newSlot);
        if (violations.Count > 0)
        {
            throw new ReservationRuleException(violations);
        }

        Slot = newSlot;
    }

    public override string ToString() => $"{Slot} {Title}";
}
