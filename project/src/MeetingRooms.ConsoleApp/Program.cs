using MeetingRooms.Domain;

// Step 02 の動作確認：予約ルール（2時間まで・営業時間内）を試す。
// （画面は「内側の層を呼ぶだけ」。ルールそのものは Domain の ReservationPolicy にある）

// "Asia/Tokyo" が見つからない環境（タイムゾーン情報が入っていない Linux など）では、UTC+9 の時計を自作する。
var tokyo = TimeZoneInfo.TryFindSystemTimeZoneById("Asia/Tokyo", out var found)
    ? found
    : TimeZoneInfo.CreateCustomTimeZone("JST", TimeSpan.FromHours(9), "日本標準時", "日本標準時");

var policy = new ReservationPolicy(
    maxDuration: TimeSpan.FromHours(2),
    businessHours: new BusinessHours(new TimeOnly(9, 0), new TimeOnly(18, 0), tokyo));

var jst = TimeSpan.FromHours(9);
DateTimeOffset At(int hour, int minute = 0, int day = 14) => new(2026, 12, day, hour, minute, 0, jst);

Console.WriteLine("=== 会議室予約 Step 02：予約ルール ===");
Console.WriteLine($"上限 {policy.MaxDuration.TotalHours}時間 / 営業時間 {policy.BusinessHours}");
Console.WriteLine();

Show(new TimeSlot(At(10), At(12)));            // OK（2時間ちょうど）
Show(new TimeSlot(At(10), At(12, 30)));        // 長すぎる
Show(new TimeSlot(At(17), At(18, 30)));        // 営業時間外
Show(new TimeSlot(At(16), At(19)));            // 両方に違反
Show(new TimeSlot(At(23), At(1, day: 15)));    // 日をまたぐ

void Show(TimeSlot slot)
{
    var violations = policy.Check(slot);
    if (violations.Count == 0)
    {
        Console.WriteLine($"{slot} → 予約できます");
        return;
    }

    Console.WriteLine($"{slot} → 予約できません");
    foreach (var v in violations)
    {
        Console.WriteLine($"    - {v.Message}");
    }
}
