using MeetingRooms.Domain;

namespace MeetingRooms.Domain.Tests;

public class ReservationPolicyTests
{
    // OS のタイムゾーン情報に頼らず、テストの中で「UTC+9 の時計」を作る。
    // （"Asia/Tokyo" などの ID は OS や設定によって見つからないことがあるため）
    private static readonly TimeZoneInfo Jst =
        TimeZoneInfo.CreateCustomTimeZone("Test/JST", TimeSpan.FromHours(9), "JST", "JST");

    private static readonly BusinessHours NineToSix = new(new TimeOnly(9, 0), new TimeOnly(18, 0), Jst);

    private static readonly ReservationPolicy Policy = new(TimeSpan.FromHours(2), NineToSix, TimeSpan.FromHours(1));

    /// <summary>2026-12-14（日本時間）の「時:分」から時刻を作る。day を変えると別の日になる。</summary>
    private static DateTimeOffset At(int hour, int minute = 0, int day = 14) =>
        new(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(9));

    private static TimeSlot Slot(DateTimeOffset start, DateTimeOffset end) => new(start, end);

    // ---- 利用時間の上限 ----

    [Theory]
    [InlineData(30)]
    [InlineData(119)]
    [InlineData(120)] // 境界値：2時間ちょうどは許可
    public void 二時間以内なら違反なし(int minutes)
    {
        var slot = Slot(At(10), At(10).AddMinutes(minutes));

        Assert.Empty(Policy.Check(slot));
    }

    [Fact]
    public void 二時間を1分でも超えると利用時間超過()
    {
        var slot = Slot(At(10), At(12, 1));

        var violation = Assert.Single(Policy.Check(slot));

        // record の値の等価性で、型と中身をまとめて確かめる
        ReservationRuleViolation expected = new DurationTooLong(TimeSpan.FromMinutes(121), TimeSpan.FromHours(2));
        Assert.Equal(expected, violation);
    }

    [Fact]
    public void 二時間を1tickでも超えると利用時間超過()
    {
        // TimeSpan の最小単位は tick（100ナノ秒）。分に丸めて比べるような実装ミスはここで見つかる（読み物003の6章）
        var slot = Slot(At(10), At(12).AddTicks(1));

        Assert.IsType<DurationTooLong>(Assert.Single(Policy.Check(slot)));
    }

    // ---- 営業時間 ----

    [Theory]
    [InlineData(9, 0, 10, 0)]   // 境界値：開始が営業開始ちょうど
    [InlineData(16, 0, 18, 0)]  // 境界値：終了が営業終了ちょうど
    [InlineData(12, 30, 13, 30)]
    public void 営業時間内なら違反なし(int sh, int sm, int eh, int em)
    {
        Assert.Empty(Policy.Check(Slot(At(sh, sm), At(eh, em))));
    }

    [Theory]
    [InlineData(8, 59, 10, 0)]  // 開始が1分早い
    [InlineData(17, 0, 18, 1)]  // 終了が1分遅い
    [InlineData(7, 0, 8, 0)]    // まるごと営業前
    [InlineData(18, 0, 19, 0)]  // まるごと営業後（18:00 開始は不可）
    public void 営業時間からはみ出すと営業時間外(int sh, int sm, int eh, int em)
    {
        var violation = Assert.Single(Policy.Check(Slot(At(sh, sm), At(eh, em))));

        Assert.IsType<OutsideBusinessHours>(violation);
    }

    [Fact]
    public void 日をまたぐ時間帯は営業時間外()
    {
        // 時刻だけを見ると 23:00 ≧ 9:00、1:00 ≦ 18:00 で「内側」に見えてしまうケース
        var slot = Slot(At(23), At(1, day: 15));

        var violation = Assert.Single(Policy.Check(slot));
        Assert.IsType<OutsideBusinessHours>(violation);
    }

    [Fact]
    public void UTCで渡されても日本時間の壁時計で判定する()
    {
        // 00:00Z-01:00Z は 日本時間 9:00-10:00 → 営業時間内
        var inside = Slot(
            new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 14, 1, 0, 0, TimeSpan.Zero));

        // 08:30Z-09:30Z は 日本時間 17:30-18:30 → 営業時間外
        var outside = Slot(
            new DateTimeOffset(2026, 12, 14, 8, 30, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 14, 9, 30, 0, TimeSpan.Zero));

        Assert.Empty(Policy.Check(inside));
        Assert.IsType<OutsideBusinessHours>(Assert.Single(Policy.Check(outside)));
    }

    // ---- 複数の違反 ----

    [Fact]
    public void 複数のルールに違反していれば全部返す()
    {
        var slot = Slot(At(17), At(20)); // 3時間、かつ 18:00 を超える

        var violations = Policy.Check(slot);

        Assert.Collection(violations,
            v => Assert.IsType<DurationTooLong>(v),
            v => Assert.IsType<OutsideBusinessHours>(v));
    }

    // ---- 生成時の検証 ----

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public void 上限が0以下のポリシーは作れない(int minutes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ReservationPolicy(TimeSpan.FromMinutes(minutes), NineToSix, TimeSpan.Zero));
    }

    [Fact]
    public void キャンセル期限までの時間が負のポリシーは作れない()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ReservationPolicy(TimeSpan.FromHours(2), NineToSix, TimeSpan.FromTicks(-1)));
    }

    [Fact]
    public void キャンセル期限までの時間は0でもよい()
    {
        var policy = new ReservationPolicy(TimeSpan.FromHours(2), NineToSix, TimeSpan.Zero);

        Assert.Equal(TimeSpan.Zero, policy.CancellationLeadTime);
    }

    [Theory]
    [InlineData(18, 9)]  // 逆転
    [InlineData(9, 9)]   // 同じ
    public void 終了が開始以前の営業時間は作れない(int open, int close)
    {
        Assert.Throws<ArgumentException>(
            () => new BusinessHours(new TimeOnly(open, 0), new TimeOnly(close, 0), Jst));
    }

    // ---- 違反の等価性（record）----

    [Fact]
    public void 違反は型と中身が同じなら等しい()
    {
        var a = new DurationTooLong(TimeSpan.FromHours(3), TimeSpan.FromHours(2));
        var b = new DurationTooLong(TimeSpan.FromHours(3), TimeSpan.FromHours(2));
        var c = new DurationTooLong(TimeSpan.FromHours(4), TimeSpan.FromHours(2));

        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
    }

    [Fact]
    public void 違反のメッセージに上限と指定時間が入る()
    {
        // 小数（2.5 など）は実行環境のカルチャで区切り文字が変わるので、テストでは整数の時間を使う
        var violation = new DurationTooLong(TimeSpan.FromHours(3), TimeSpan.FromHours(2));

        Assert.Contains("2時間まで", violation.Message);
        Assert.Contains("指定：3時間", violation.Message);
    }
}
