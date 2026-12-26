namespace MeetingRooms.Domain;

/// <summary>
/// 予約ルールに違反した状態で、予約を作成・変更しようとしたときの例外。
/// </summary>
/// <remarks>
/// 画面は先に Reservation.Validate や ReservationPolicy.Check で違反を表示するのが基本。
/// この例外は「それをすり抜けて不正な予約が作られること」を防ぐ最後の守り。
/// エラーの返し方は Step 07 で見直す。
/// </remarks>
public sealed class ReservationRuleException : Exception
{
    public ReservationRuleException(IReadOnlyList<ReservationRuleViolation> violations)
        : base(BuildMessage(violations))
    {
        Violations = violations;
    }

    /// <summary>違反の一覧（1件以上）。</summary>
    public IReadOnlyList<ReservationRuleViolation> Violations { get; }

    private static string BuildMessage(IReadOnlyList<ReservationRuleViolation> violations)
    {
        ArgumentNullException.ThrowIfNull(violations);
        if (violations.Count == 0)
        {
            throw new ArgumentException("違反が1件もないのに例外を作ろうとしています。", nameof(violations));
        }

        return "予約ルールに違反しています：" + string.Join(" ", violations.Select(v => v.Message));
    }
}
