namespace MeetingRooms.Domain;

/// <summary>
/// 予約（エンティティ）。時間帯を変えても、ID が同じなら同じ予約。
/// </summary>
/// <remarks>
/// - 部屋は Room オブジェクトではなく RoomId で持つ（ID 参照）。理由は Step 03 の解説を参照。
/// - コンストラクターは private。新しい予約は Create からしか作れず、作成時のルール違反は必ず弾かれる。
/// - 状態（仮予約 → 確定 → キャンセル済み）は Status で持ち、状態を変えるのは Confirm / Cancel だけ（Step 04）。
/// - 各操作には「違反の一覧を返す CheckXxx」と「違反があれば例外を投げて実行する Xxx」の2つを用意している。
///   画面は CheckXxx で理由を表示し、Xxx の例外は最後の守り（Step 03 の Validate / Create と同じ考え方）。
/// - 「今」の時刻は引数 now で受け取る。Step 07 で TimeProvider に置き換えるかを検討する。
/// - 同じ部屋の重なり禁止は Step 05 で扱う。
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
        Status = ReservationStatus.Tentative;
    }

    /// <summary>予約した部屋の ID。</summary>
    public RoomId RoomId { get; }

    /// <summary>予約の時間帯。</summary>
    public TimeSlot Slot { get; private set; }

    /// <summary>件名（前後の空白は取り除いて保持する）。</summary>
    public string Title { get; }

    /// <summary>予約の状態。作成直後は仮予約。</summary>
    public ReservationStatus Status { get; private set; }

    // ---- 作成 ----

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
    /// 予約を新しく作る（状態は仮予約）。ルール違反があれば ReservationRuleException を投げる。
    /// </summary>
    /// <remarks>
    /// ID は外から受け取る。生成方法（Guid v7、DB の採番など）を呼び出し側が決められ、テストでは固定の ID を渡せる。
    /// </remarks>
    public static Reservation Create(
        ReservationId id, RoomId roomId, TimeSlot slot, string title, ReservationPolicy policy)
    {
        ThrowIfAny(Validate(slot, title, policy));
        return new Reservation(id, roomId, slot, title.Trim());
    }

    // ---- 確定 ----

    /// <summary>確定できるかを調べる。仮予約で、まだ開始時刻になっていなければ確定できる。</summary>
    public IReadOnlyList<ReservationRuleViolation> CheckConfirm(DateTimeOffset now)
    {
        if (Status != ReservationStatus.Tentative)
        {
            return [new NotAllowedInStatus(Status, ReservationOperation.Confirm)];
        }

        if (now >= Slot.Start)
        {
            return [new ReservationAlreadyStarted(Slot.Start)];
        }

        return [];
    }

    /// <summary>仮予約を確定する。できなければ ReservationRuleException（状態は変わらない）。</summary>
    public void Confirm(DateTimeOffset now)
    {
        ThrowIfAny(CheckConfirm(now));
        Status = ReservationStatus.Confirmed;
    }

    // ---- キャンセル ----

    /// <summary>
    /// キャンセル期限。この時刻ちょうどまではキャンセルできる。キャンセル済みなら null（期限という考え方がない）。
    /// </summary>
    /// <remarks>
    /// 仮予約は開始時刻まで、確定は開始の policy.CancellationLeadTime 前まで。
    /// 確定は参加者に案内済みのことが多く、直前の取り消しは他の人の予定に響くため、仮予約より早く締め切る。
    /// </remarks>
    public DateTimeOffset? CancellationDeadline(ReservationPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);

        return Status switch
        {
            ReservationStatus.Tentative => Slot.Start,
            ReservationStatus.Confirmed => Slot.Start - policy.CancellationLeadTime,
            _ => null,
        };
    }

    /// <summary>キャンセルできるかを調べる。</summary>
    public IReadOnlyList<ReservationRuleViolation> CheckCancel(DateTimeOffset now, ReservationPolicy policy)
    {
        if (CancellationDeadline(policy) is not { } deadline)
        {
            return [new NotAllowedInStatus(Status, ReservationOperation.Cancel)];
        }

        if (now > deadline)
        {
            return [new CancellationDeadlinePassed(deadline)];
        }

        return [];
    }

    /// <summary>キャンセルする。できなければ ReservationRuleException（状態は変わらない）。</summary>
    public void Cancel(DateTimeOffset now, ReservationPolicy policy)
    {
        ThrowIfAny(CheckCancel(now, policy));
        Status = ReservationStatus.Cancelled;
    }

    // ---- 時間帯の変更 ----

    /// <summary>
    /// 時間帯を変更できるかを調べる。変更できるのは仮予約だけ。
    /// 状態で弾かれたときは、時間帯のルールは調べない（直しても変更できないので、知らせても役に立たない）。
    /// </summary>
    public IReadOnlyList<ReservationRuleViolation> CheckReschedule(TimeSlot newSlot, ReservationPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(newSlot);
        ArgumentNullException.ThrowIfNull(policy);

        if (Status != ReservationStatus.Tentative)
        {
            return [new NotAllowedInStatus(Status, ReservationOperation.Reschedule)];
        }

        return policy.Check(newSlot);
    }

    /// <summary>
    /// 時間帯を変更する（仮予約のときだけ）。新しい時間帯にも予約ルールを適用する。
    /// 確定後に変えたいときは、キャンセルして取り直す。
    /// </summary>
    public void Reschedule(TimeSlot newSlot, ReservationPolicy policy)
    {
        ThrowIfAny(CheckReschedule(newSlot, policy));
        Slot = newSlot;
    }

    public override string ToString() => $"{Slot} {Title}［{Status.DisplayName}］";

    private static void ThrowIfAny(IReadOnlyList<ReservationRuleViolation> violations)
    {
        if (violations.Count > 0)
        {
            throw new ReservationRuleException(violations);
        }
    }
}
