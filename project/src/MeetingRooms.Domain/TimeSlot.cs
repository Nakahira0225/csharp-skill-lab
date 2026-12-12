namespace MeetingRooms.Domain;

/// <summary>
/// 予約の時間帯を表す値オブジェクト。
/// 開始を含み終了を含まない半開区間 [Start, End) として扱う。
/// </summary>
/// <remarks>
/// - 終了が開始より後であることをコンストラクターで保証する（不正な状態のインスタンスを作らせない）。
/// - プロパティは get のみ。init を付けないことで、<c>with</c> 式で検証をすり抜けた値を作れないようにしている。
/// - record にすることで、Start と End が同じなら同じ値とみなす（値の等価性）。
/// </remarks>
public sealed record TimeSlot
{
    public TimeSlot(DateTimeOffset start, DateTimeOffset end)
    {
        if (end <= start)
        {
            throw new ArgumentException(
                $"終了時刻（{end:yyyy-MM-dd HH:mm}）は開始時刻（{start:yyyy-MM-dd HH:mm}）より後にしてください。",
                nameof(end));
        }

        Start = start;
        End = end;
    }

    /// <summary>開始時刻（この時刻を含む）。</summary>
    public DateTimeOffset Start { get; }

    /// <summary>終了時刻（この時刻を含まない）。</summary>
    public DateTimeOffset End { get; }

    /// <summary>利用時間の長さ。</summary>
    public TimeSpan Duration => End - Start;

    /// <summary>
    /// 2つの時間帯が重なっているかを判定する。
    /// 半開区間なので「10:00-11:00」と「11:00-12:00」は重ならない。
    /// </summary>
    public bool Overlaps(TimeSlot other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Start < other.End && other.Start < End;
    }

    /// <summary>指定した時刻がこの時間帯に含まれるかを判定する（終了時刻ちょうどは含まない）。</summary>
    public bool Contains(DateTimeOffset instant) => Start <= instant && instant < End;

    public override string ToString() =>
        Start.Date == End.Date
            ? $"{Start:yyyy-MM-dd HH:mm}-{End:HH:mm}"
            : $"{Start:yyyy-MM-dd HH:mm}-{End:yyyy-MM-dd HH:mm}";
}
