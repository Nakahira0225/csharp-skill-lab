using MeetingRooms.Domain;

namespace MeetingRooms.Domain.Tests;

public class TimeSlotTests
{
    private static readonly TimeSpan Jst = TimeSpan.FromHours(9);

    /// <summary>2026-12-14 の「時:分」から時刻を作るテスト用ヘルパー。</summary>
    private static DateTimeOffset At(int hour, int minute = 0) =>
        new(2026, 12, 14, hour, minute, 0, Jst);

    private static TimeSlot Slot(int startHour, int endHour) => new(At(startHour), At(endHour));

    // ---- 生成 ----

    [Fact]
    public void 開始より後の終了なら生成できる()
    {
        var slot = new TimeSlot(At(10), At(11, 30));

        Assert.Equal(At(10), slot.Start);
        Assert.Equal(At(11, 30), slot.End);
        Assert.Equal(TimeSpan.FromMinutes(90), slot.Duration);
    }

    [Fact]
    public void 終了が開始と同じなら例外()
    {
        Assert.Throws<ArgumentException>(() => new TimeSlot(At(10), At(10)));
    }

    [Fact]
    public void 終了が開始より前なら例外()
    {
        Assert.Throws<ArgumentException>(() => new TimeSlot(At(11), At(10)));
    }

    // ---- 重なり判定 ----

    [Theory]
    [InlineData(10, 12, 11, 13)] // 後ろが一部重なる
    [InlineData(11, 13, 10, 12)] // 前が一部重なる
    [InlineData(10, 14, 11, 12)] // 相手を完全に含む
    [InlineData(11, 12, 10, 14)] // 相手に完全に含まれる
    [InlineData(10, 12, 10, 12)] // まったく同じ
    public void 時間帯の一部でも共有していれば重なる(int aStart, int aEnd, int bStart, int bEnd)
    {
        var a = Slot(aStart, aEnd);
        var b = Slot(bStart, bEnd);

        Assert.True(a.Overlaps(b));
        Assert.True(b.Overlaps(a)); // 重なり判定は対称であるべき
    }

    [Theory]
    [InlineData(10, 11, 11, 12)] // 終了と開始が接している（境界値）
    [InlineData(11, 12, 10, 11)] // 逆向きに接している
    [InlineData(9, 10, 13, 14)]  // 離れている
    public void 接しているだけ_または離れていれば重ならない(int aStart, int aEnd, int bStart, int bEnd)
    {
        var a = Slot(aStart, aEnd);
        var b = Slot(bStart, bEnd);

        Assert.False(a.Overlaps(b));
        Assert.False(b.Overlaps(a));
    }

    // ---- 時刻を含むか ----

    [Fact]
    public void 開始時刻ちょうどは含み_終了時刻ちょうどは含まない()
    {
        var slot = Slot(10, 11);

        Assert.True(slot.Contains(At(10)));
        Assert.True(slot.Contains(At(10, 59)));
        Assert.False(slot.Contains(At(11)));
    }

    // ---- 値の等価性 ----

    [Fact]
    public void 開始と終了が同じなら等しい()
    {
        Assert.Equal(Slot(10, 11), Slot(10, 11));
        Assert.NotEqual(Slot(10, 11), Slot(10, 12));
    }

    [Fact]
    public void オフセットが違っても同じ瞬間なら等しい()
    {
        // 10:00(+09:00) と 01:00(+00:00) は同じ瞬間。DateTimeOffset の等価性は「瞬間」で比べる。
        var jst = new TimeSlot(At(10), At(11));
        var utc = new TimeSlot(
            new DateTimeOffset(2026, 12, 14, 1, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 14, 2, 0, 0, TimeSpan.Zero));

        Assert.Equal(jst, utc);
    }
}
