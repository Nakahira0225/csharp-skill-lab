using MeetingRooms.Domain;
using static MeetingRooms.Domain.Tests.TestData;

namespace MeetingRooms.Domain.Tests;

public class ReservationTests
{
    private static readonly TimeSlot TenToEleven = new(At(10), At(11));

    private static Reservation CreateValid(string title = "定例会議") =>
        Reservation.Create(ReservationIdOf(1), RoomIdOf(1), TenToEleven, title, Policy);

    // ---- 作成 ----

    [Fact]
    public void ルールを満たせば予約を作成できる()
    {
        var reservation = Reservation.Create(ReservationIdOf(1), RoomIdOf(2), TenToEleven, "定例会議", Policy);

        Assert.Equal(ReservationIdOf(1), reservation.Id);
        Assert.Equal(RoomIdOf(2), reservation.RoomId);
        Assert.Equal(TenToEleven, reservation.Slot);
        Assert.Equal("定例会議", reservation.Title);
    }

    [Fact]
    public void 件名の前後の空白は取り除かれる()
    {
        Assert.Equal("定例会議", CreateValid("　定例会議 ").Title); // 全角スペースも空白として扱われる
    }

    [Fact]
    public void 予約ルールに違反すると作成できず違反の一覧が例外に入る()
    {
        var tooLong = new TimeSlot(At(10), At(13)); // 3時間

        var ex = Assert.Throws<ReservationRuleException>(
            () => Reservation.Create(ReservationIdOf(1), RoomIdOf(1), tooLong, "定例会議", Policy));

        ReservationRuleViolation expected = new DurationTooLong(TimeSpan.FromHours(3), TimeSpan.FromHours(2));
        Assert.Equal(expected, Assert.Single(ex.Violations));
    }

    // ---- 件名の検証（Validate） ----

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void 件名が空なら件名必須の違反(string title)
    {
        var violation = Assert.Single(Reservation.Validate(TenToEleven, title, Policy));

        Assert.IsType<TitleRequired>(violation);
    }

    [Fact]
    public void 件名がnullでも件名必須の違反()
    {
        Assert.IsType<TitleRequired>(Assert.Single(Reservation.Validate(TenToEleven, null, Policy)));
    }

    [Fact]
    public void 件名は50文字ちょうどまで使える()
    {
        Assert.Empty(Reservation.Validate(TenToEleven, new string('a', 50), Policy));
    }

    [Fact]
    public void 件名が51文字なら文字数超過の違反()
    {
        var violation = Assert.Single(Reservation.Validate(TenToEleven, new string('a', 51), Policy));

        ReservationRuleViolation expected = new TitleTooLong(51, 50);
        Assert.Equal(expected, violation);
    }

    [Fact]
    public void 件名の文字数は前後の空白を除いて数える()
    {
        // 空白込みだと 52 文字だが、取り除くと 50 文字なので OK
        Assert.Empty(Reservation.Validate(TenToEleven, " " + new string('a', 50) + " ", Policy));
    }

    [Fact]
    public void サロゲートペアの文字は2文字として数える()
    {
        // 「𠮷」は string.Length で 2。25個で 50 → OK、26個で 52 → NG。
        // DB の列の長さ（UTF-16 のコード単位）と揃えるための仕様で、このテストはその仕様の記録でもある。
        var ok = string.Concat(Enumerable.Repeat("𠮷", 25));
        var ng = string.Concat(Enumerable.Repeat("𠮷", 26));

        Assert.Empty(Reservation.Validate(TenToEleven, ok, Policy));
        Assert.IsType<TitleTooLong>(Assert.Single(Reservation.Validate(TenToEleven, ng, Policy)));
    }

    [Fact]
    public void 件名と時間帯の両方に違反していれば全部返す()
    {
        var slot = new TimeSlot(At(17), At(20)); // 3時間、かつ営業時間外

        var violations = Reservation.Validate(slot, "", Policy);

        Assert.Collection(violations,
            v => Assert.IsType<TitleRequired>(v),
            v => Assert.IsType<DurationTooLong>(v),
            v => Assert.IsType<OutsideBusinessHours>(v));
    }

    // ---- 時間帯の変更 ----

    [Fact]
    public void 時間帯を変更してもIDは変わらず同じ予約のまま()
    {
        var reservation = CreateValid();
        var before = CreateValid(); // 同じ ID の別インスタンス

        var newSlot = new TimeSlot(At(14), At(15, 30));
        reservation.Reschedule(newSlot, Policy);

        Assert.Equal(newSlot, reservation.Slot);
        Assert.Equal(before, reservation); // 時間帯が違っても、ID が同じなので等しい
    }

    [Fact]
    public void 変更後の時間帯がルール違反なら変更されない()
    {
        var reservation = CreateValid();
        var outside = new TimeSlot(At(17, 30), At(18, 30));

        var ex = Assert.Throws<ReservationRuleException>(() => reservation.Reschedule(outside, Policy));

        Assert.IsType<OutsideBusinessHours>(Assert.Single(ex.Violations));
        Assert.Equal(TenToEleven, reservation.Slot); // 元のまま
    }

    // ---- 例外 ----

    [Fact]
    public void 例外のメッセージに違反の内容が入る()
    {
        var ex = new ReservationRuleException([new TitleRequired()]);

        Assert.Contains("件名を入力してください。", ex.Message);
    }

    [Fact]
    public void 違反が0件の例外は作れない()
    {
        Assert.Throws<ArgumentException>(() => new ReservationRuleException([]));
    }
}
