using MeetingRooms.Domain;

namespace MeetingRooms.Domain.Tests;

/// <summary>複数のテストクラスで使う共通のテストデータ。</summary>
internal static class TestData
{
    public static readonly TimeZoneInfo Jst =
        TimeZoneInfo.CreateCustomTimeZone("Test/JST", TimeSpan.FromHours(9), "JST", "JST");

    /// <summary>上限2時間・営業時間 9:00〜18:00（日本時間）・確定済みのキャンセルは開始1時間前まで。</summary>
    public static readonly ReservationPolicy Policy =
        new(TimeSpan.FromHours(2), new BusinessHours(new TimeOnly(9, 0), new TimeOnly(18, 0), Jst), TimeSpan.FromHours(1));

    /// <summary>2026-12-14（日本時間）の「時:分」から時刻を作る。</summary>
    public static DateTimeOffset At(int hour, int minute = 0) =>
        new(2026, 12, 14, hour, minute, 0, TimeSpan.FromHours(9));

    /// <summary>テストで値を固定するための ID（Guid の末尾だけ変える）。</summary>
    public static RoomId RoomIdOf(int n) => new(new Guid($"00000000-0000-0000-0000-{n:D12}"));

    public static ReservationId ReservationIdOf(int n) => new(new Guid($"00000000-0000-0000-0000-{n:D12}"));
}
