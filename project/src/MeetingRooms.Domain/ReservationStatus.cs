namespace MeetingRooms.Domain;

/// <summary>予約の状態。</summary>
/// <remarks>
/// 遷移は「仮予約 → 確定」「仮予約 → キャンセル済み」「確定 → キャンセル済み」の3本だけ。
/// キャンセル済みは終点で、そこから戻る遷移はない（取り直すときは新しい予約を作る）。
/// </remarks>
public enum ReservationStatus
{
    /// <summary>仮予約。枠を押さえただけの状態。時間帯の変更ができる。</summary>
    Tentative,

    /// <summary>確定。参加者に案内してよい状態。時間帯は変えられない。</summary>
    Confirmed,

    /// <summary>キャンセル済み。終点。</summary>
    Cancelled,
}

/// <summary>予約に対する操作の種類。ルール違反のメッセージで「何をしようとしたか」を伝えるために使う。</summary>
public enum ReservationOperation
{
    Confirm,
    Cancel,
    Reschedule,
}

/// <summary>画面やメッセージに出す日本語名。</summary>
/// <remarks>
/// C# 14 の拡張メンバー（extension ブロック）で、enum に「プロパティ」を足している。
/// 従来の拡張メソッドなら <c>status.ToDisplayName()</c>、こちらは <c>status.DisplayName</c> と書ける。
/// </remarks>
public static class ReservationStatusDisplay
{
    extension(ReservationStatus status)
    {
        public string DisplayName => status switch
        {
            ReservationStatus.Tentative => "仮予約",
            ReservationStatus.Confirmed => "確定",
            ReservationStatus.Cancelled => "キャンセル済み",
            _ => status.ToString(),
        };
    }

    extension(ReservationOperation operation)
    {
        public string DisplayName => operation switch
        {
            ReservationOperation.Confirm => "確定",
            ReservationOperation.Cancel => "キャンセル",
            ReservationOperation.Reschedule => "時間帯の変更",
            _ => operation.ToString(),
        };
    }
}
