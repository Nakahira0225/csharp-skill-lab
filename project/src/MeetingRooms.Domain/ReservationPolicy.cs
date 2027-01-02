namespace MeetingRooms.Domain;

/// <summary>
/// 予約に関する会社の方針（利用時間の上限・営業時間・キャンセル期限）をまとめたポリシー。
/// </summary>
/// <remarks>
/// - TimeSlot は「時間帯」という汎用の概念なので、会社ごとに変わりうるルールは持たせず、ここに分ける。
/// - 違反は例外ではなく一覧で返す。利用者の入力ミスは日常的に起こるもので、
///   しかも複数の違反をまとめて知らせたいため。エラーの返し方は Step 07 で見直す。
/// </remarks>
public sealed class ReservationPolicy
{
    public ReservationPolicy(TimeSpan maxDuration, BusinessHours businessHours, TimeSpan cancellationLeadTime)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maxDuration, TimeSpan.Zero);
        ArgumentNullException.ThrowIfNull(businessHours);
        ArgumentOutOfRangeException.ThrowIfLessThan(cancellationLeadTime, TimeSpan.Zero);

        MaxDuration = maxDuration;
        BusinessHours = businessHours;
        CancellationLeadTime = cancellationLeadTime;
    }

    /// <summary>1回の予約で使える最大の時間（この長さちょうどは許可）。</summary>
    public TimeSpan MaxDuration { get; }

    /// <summary>予約できる営業時間。</summary>
    public BusinessHours BusinessHours { get; }

    /// <summary>
    /// 確定済みの予約を、開始のどれだけ前までキャンセルできるか（0 なら開始時刻ちょうどまで）。
    /// </summary>
    /// <remarks>仮予約には適用しない（仮予約は開始時刻までキャンセルできる）。状態による違いは Reservation が判断する。</remarks>
    public TimeSpan CancellationLeadTime { get; }

    /// <summary>
    /// 時間帯がルールを満たしているかを調べ、違反をすべて返す。違反がなければ空の一覧。
    /// </summary>
    public IReadOnlyList<ReservationRuleViolation> Check(TimeSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);

        List<ReservationRuleViolation> violations = [];

        if (slot.Duration > MaxDuration)
        {
            violations.Add(new DurationTooLong(slot.Duration, MaxDuration));
        }

        if (!BusinessHours.Contains(slot))
        {
            violations.Add(new OutsideBusinessHours(BusinessHours));
        }

        return violations;
    }
}
