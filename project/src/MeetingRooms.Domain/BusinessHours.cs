namespace MeetingRooms.Domain;

/// <summary>
/// 営業時間を表す値オブジェクト。
/// 「何時から何時まで」に加えて、「どのタイムゾーンの壁時計で判定するか」も一緒に持つ。
/// </summary>
/// <remarks>
/// - 夜をまたぐ営業時間（22:00-翌5:00 など）は扱わない。Close は Open より後であること。
/// - 判定は、TimeSlot をこのタイムゾーンの現地時刻に変換してから行う。
///   入力の DateTimeOffset がどのオフセットで来ても（UTC でも）同じ結果になる。
/// </remarks>
public sealed record BusinessHours
{
    public BusinessHours(TimeOnly open, TimeOnly close, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        if (close <= open)
        {
            throw new ArgumentException(
                $"終了（{close:HH:mm}）は開始（{open:HH:mm}）より後にしてください。夜をまたぐ営業時間は扱いません。",
                nameof(close));
        }

        Open = open;
        Close = close;
        TimeZone = timeZone;
    }

    /// <summary>営業開始（この時刻ちょうどから利用できる）。</summary>
    public TimeOnly Open { get; }

    /// <summary>営業終了（この時刻ちょうどまで利用できる）。</summary>
    public TimeOnly Close { get; }

    /// <summary>営業時間を判定するときの基準となるタイムゾーン。</summary>
    public TimeZoneInfo TimeZone { get; }

    /// <summary>
    /// 時間帯が営業時間に収まっているかを判定する。
    /// 開始・終了とも同じ日で、Open ≦ 開始 かつ 終了 ≦ Close なら収まっている。
    /// </summary>
    public bool Contains(TimeSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);

        var localStart = TimeZoneInfo.ConvertTime(slot.Start, TimeZone);
        var localEnd = TimeZoneInfo.ConvertTime(slot.End, TimeZone);

        return localStart.Date == localEnd.Date
            && TimeOnly.FromDateTime(localStart.DateTime) >= Open
            && TimeOnly.FromDateTime(localEnd.DateTime) <= Close;
    }

    public override string ToString() => $"{Open:HH:mm}-{Close:HH:mm}（{TimeZone.Id}）";
}
