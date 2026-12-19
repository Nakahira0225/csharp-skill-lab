namespace MeetingRooms.Domain;

/// <summary>
/// 予約の時間帯に関するルール（利用時間の上限・営業時間）をまとめたポリシー。
/// </summary>
/// <remarks>
/// - TimeSlot は「時間帯」という汎用の概念なので、会社ごとに変わりうるルールは持たせず、ここに分ける。
/// - 違反は例外ではなく一覧で返す。利用者の入力ミスは日常的に起こるもので、
///   しかも複数の違反をまとめて知らせたいため。エラーの返し方は Step 07 で見直す。
/// </remarks>
public sealed class ReservationPolicy
{
    public ReservationPolicy(TimeSpan maxDuration, BusinessHours businessHours)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maxDuration, TimeSpan.Zero);
        ArgumentNullException.ThrowIfNull(businessHours);

        MaxDuration = maxDuration;
        BusinessHours = businessHours;
    }

    /// <summary>1回の予約で使える最大の時間（この長さちょうどは許可）。</summary>
    public TimeSpan MaxDuration { get; }

    /// <summary>予約できる営業時間。</summary>
    public BusinessHours BusinessHours { get; }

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
