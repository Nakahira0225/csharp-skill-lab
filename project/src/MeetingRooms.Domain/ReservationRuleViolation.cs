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
