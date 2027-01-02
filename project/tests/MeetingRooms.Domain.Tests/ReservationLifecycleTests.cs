using MeetingRooms.Domain;
using static MeetingRooms.Domain.Tests.TestData;

namespace MeetingRooms.Domain.Tests;

/// <summary>
/// 予約の状態遷移（仮予約 → 確定 → キャンセル済み）とキャンセル期限のテスト。
/// 前提の状態が結果を左右するので、テスト名は「〈前提の状態〉は〈条件〉なら〈結果〉」の順に書く（読み物003の2章）。
/// </summary>
public class ReservationLifecycleTests
{
    // 予約の時間帯は 2026-12-14 10:00-11:00（日本時間）。
    // Policy のキャンセル期限は「確定済みは開始1時間前まで」なので、確定済みの期限は 9:00。
    private static readonly TimeSlot TenToEleven = new(At(10), At(11));

    /// <summary>準備のための「今」。どの操作も間に合う時刻。</summary>
    private static readonly DateTimeOffset EarlyMorning = At(7);

    private static Reservation Tentative() =>
        Reservation.Create(ReservationIdOf(1), RoomIdOf(1), TenToEleven, "定例会議", Policy);

    private static Reservation InStatus(ReservationStatus status)
    {
        var reservation = Tentative();
        if (status == ReservationStatus.Confirmed)
        {
            reservation.Confirm(EarlyMorning);
        }
        else if (status == ReservationStatus.Cancelled)
        {
            reservation.Cancel(EarlyMorning, Policy);
        }

        Assert.Equal(status, reservation.Status); // 準備が意図どおりかを確かめておく
        return reservation;
    }

    // ---- 作成直後 ----

    [Fact]
    public void 作成直後は仮予約()
    {
        Assert.Equal(ReservationStatus.Tentative, Tentative().Status);
    }

    // ---- 確定 ----

    [Fact]
    public void 仮予約は開始前なら確定できる()
    {
        var reservation = Tentative();

        reservation.Confirm(At(9, 59));

        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
    }

    [Fact]
    public void 仮予約は開始の1tick前でも確定できる()
    {
        Assert.Empty(Tentative().CheckConfirm(At(10).AddTicks(-1)));
    }

    [Fact]
    public void 仮予約は開始時刻ちょうどになると確定できない()
    {
        var violation = Assert.Single(Tentative().CheckConfirm(At(10)));

        ReservationRuleViolation expected = new ReservationAlreadyStarted(At(10));
        Assert.Equal(expected, violation);
    }

    [Theory]
    [InlineData(ReservationStatus.Confirmed)]
    [InlineData(ReservationStatus.Cancelled)]
    public void 仮予約以外は確定できない(ReservationStatus status)
    {
        var violation = Assert.Single(InStatus(status).CheckConfirm(EarlyMorning));

        ReservationRuleViolation expected = new NotAllowedInStatus(status, ReservationOperation.Confirm);
        Assert.Equal(expected, violation);
    }

    [Fact]
    public void 確定に失敗すると例外になり状態は元のまま()
    {
        var reservation = InStatus(ReservationStatus.Cancelled);

        var ex = Assert.Throws<ReservationRuleException>(() => reservation.Confirm(EarlyMorning));

        Assert.IsType<NotAllowedInStatus>(Assert.Single(ex.Violations));
        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
    }

    // ---- キャンセル期限 ----

    [Fact]
    public void 仮予約のキャンセル期限は開始時刻()
    {
        Assert.Equal<DateTimeOffset?>(At(10), Tentative().CancellationDeadline(Policy));
    }

    [Fact]
    public void 確定済みのキャンセル期限は開始の1時間前()
    {
        Assert.Equal<DateTimeOffset?>(At(9), InStatus(ReservationStatus.Confirmed).CancellationDeadline(Policy));
    }

    [Fact]
    public void キャンセル済みにはキャンセル期限がない()
    {
        Assert.Null(InStatus(ReservationStatus.Cancelled).CancellationDeadline(Policy));
    }

    // ---- キャンセル ----

    [Fact]
    public void 仮予約は開始時刻ちょうどまでキャンセルできる()
    {
        var reservation = Tentative();

        reservation.Cancel(At(10), Policy);

        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
    }

    [Fact]
    public void 仮予約は開始時刻を1tick過ぎるとキャンセルできない()
    {
        var violation = Assert.Single(Tentative().CheckCancel(At(10).AddTicks(1), Policy));

        ReservationRuleViolation expected = new CancellationDeadlinePassed(At(10));
        Assert.Equal(expected, violation);
    }

    [Fact]
    public void 確定済みは期限ちょうどまでキャンセルできる()
    {
        var reservation = InStatus(ReservationStatus.Confirmed);

        reservation.Cancel(At(9), Policy);

        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
    }

    [Fact]
    public void 確定済みは期限を1tick過ぎるとキャンセルできない()
    {
        var reservation = InStatus(ReservationStatus.Confirmed);

        var violation = Assert.Single(reservation.CheckCancel(At(9).AddTicks(1), Policy));

        ReservationRuleViolation expected = new CancellationDeadlinePassed(At(9));
        Assert.Equal(expected, violation);
    }

    [Fact]
    public void キャンセル済みはもう一度キャンセルできない()
    {
        var violation = Assert.Single(InStatus(ReservationStatus.Cancelled).CheckCancel(EarlyMorning, Policy));

        ReservationRuleViolation expected = new NotAllowedInStatus(ReservationStatus.Cancelled, ReservationOperation.Cancel);
        Assert.Equal(expected, violation);
    }

    [Fact]
    public void キャンセルに失敗すると例外になり状態は元のまま()
    {
        var reservation = InStatus(ReservationStatus.Confirmed);

        var ex = Assert.Throws<ReservationRuleException>(() => reservation.Cancel(At(9, 30), Policy));

        Assert.IsType<CancellationDeadlinePassed>(Assert.Single(ex.Violations));
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
    }

    [Fact]
    public void 期限の判定は今の時刻のオフセットに左右されない()
    {
        var reservation = InStatus(ReservationStatus.Confirmed);

        // 日本時間 9:00 ＝ UTC 0:00。同じ瞬間なので、期限ちょうど扱いでキャンセルできる。
        var nineJstInUtc = new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);

        Assert.Empty(reservation.CheckCancel(nineJstInUtc, Policy));
        Assert.Single(reservation.CheckCancel(nineJstInUtc.AddMinutes(1), Policy));
    }

    [Fact]
    public void キャンセル期限が0なら確定済みも開始時刻ちょうどまでキャンセルできる()
    {
        var noLeadTime = new ReservationPolicy(Policy.MaxDuration, Policy.BusinessHours, TimeSpan.Zero);
        var reservation = InStatus(ReservationStatus.Confirmed);

        Assert.Empty(reservation.CheckCancel(At(10), noLeadTime));
        Assert.Single(reservation.CheckCancel(At(10).AddTicks(1), noLeadTime));
    }

    // ---- 時間帯の変更と状態 ----

    [Theory]
    [InlineData(ReservationStatus.Confirmed)]
    [InlineData(ReservationStatus.Cancelled)]
    public void 仮予約以外は時間帯を変更できない(ReservationStatus status)
    {
        var reservation = InStatus(status);
        var newSlot = new TimeSlot(At(14), At(15));

        var ex = Assert.Throws<ReservationRuleException>(() => reservation.Reschedule(newSlot, Policy));

        ReservationRuleViolation expected = new NotAllowedInStatus(status, ReservationOperation.Reschedule);
        Assert.Equal(expected, Assert.Single(ex.Violations));
        Assert.Equal(TenToEleven, reservation.Slot); // 元のまま
    }

    [Fact]
    public void 状態で変更できないときは時間帯のルール違反は返さない()
    {
        var reservation = InStatus(ReservationStatus.Confirmed);
        var tooLong = new TimeSlot(At(10), At(13)); // 3時間（これ自体もルール違反）

        var violation = Assert.Single(reservation.CheckReschedule(tooLong, Policy));

        Assert.IsType<NotAllowedInStatus>(violation);
    }

    // ---- 表示 ----

    [Fact]
    public void 状態違反のメッセージに状態と操作の名前が入る()
    {
        var violation = new NotAllowedInStatus(ReservationStatus.Cancelled, ReservationOperation.Confirm);

        Assert.Equal("状態が「キャンセル済み」の予約に「確定」はできません。", violation.Message);
    }

    [Fact]
    public void 予約の文字列表現に状態が入る()
    {
        Assert.Contains("［確定］", InStatus(ReservationStatus.Confirmed).ToString());
    }
}
