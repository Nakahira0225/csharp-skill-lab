namespace MeetingRooms.Domain;

/// <summary>
/// 予約ルール違反を表す型の基底。違反の種類ごとに派生 record を作る。
/// </summary>
/// <remarks>
/// Message はフィールドを持たない計算プロパティなので、record の等価性の比較には含まれない。
/// 比べられるのは「違反の種類（型）」と、派生 record の位置指定パラメーターの値だけ。
/// </remarks>
public abstract record ReservationRuleViolation
{
    /// <summary>利用者に見せるメッセージ。</summary>
    public abstract string Message { get; }
}

/// <summary>利用時間が上限を超えている。</summary>
public sealed record DurationTooLong(TimeSpan Requested, TimeSpan Limit) : ReservationRuleViolation
{
    public override string Message =>
        $"利用時間は{Limit.TotalHours:0.##}時間までです（指定：{Requested.TotalHours:0.##}時間）。";
}

/// <summary>営業時間の外にはみ出している（日をまたぐ場合も含む）。</summary>
public sealed record OutsideBusinessHours(BusinessHours Hours) : ReservationRuleViolation
{
    public override string Message =>
        $"営業時間（{Hours.Open:HH:mm}〜{Hours.Close:HH:mm}）の範囲で指定してください。";
}

/// <summary>件名が空（または空白だけ）。</summary>
public sealed record TitleRequired : ReservationRuleViolation
{
    public override string Message => "件名を入力してください。";
}

/// <summary>件名が長すぎる。</summary>
public sealed record TitleTooLong(int Length, int Limit) : ReservationRuleViolation
{
    public override string Message => $"件名は{Limit}文字までです（指定：{Length}文字）。";
}

/// <summary>今の状態ではその操作ができない（例：キャンセル済みの予約を確定しようとした）。</summary>
public sealed record NotAllowedInStatus(ReservationStatus Current, ReservationOperation Operation)
    : ReservationRuleViolation
{
    public override string Message =>
        $"状態が「{Current.DisplayName}」の予約に「{Operation.DisplayName}」はできません。";
}

/// <summary>キャンセル期限を過ぎている。</summary>
public sealed record CancellationDeadlinePassed(DateTimeOffset Deadline) : ReservationRuleViolation
{
    public override string Message => $"キャンセル期限（{Deadline:yyyy-MM-dd HH:mm}）を過ぎています。";
}

/// <summary>開始時刻を過ぎているので確定できない。</summary>
public sealed record ReservationAlreadyStarted(DateTimeOffset Start) : ReservationRuleViolation
{
    public override string Message => $"開始時刻（{Start:yyyy-MM-dd HH:mm}）以降は確定できません。";
}
