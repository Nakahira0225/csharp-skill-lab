using MeetingRooms.Domain;

// Step 01 の動作確認：TimeSlot の重なり判定を試す。
// （画面は「内側の層を呼ぶだけ」。判定ロジックは Domain にある）

var jst = TimeSpan.FromHours(9);
DateTimeOffset At(int hour, int minute = 0) => new(2026, 12, 14, hour, minute, 0, jst);

var morning = new TimeSlot(At(10), At(11));
var lunch = new TimeSlot(At(10, 30), At(12));
var afternoon = new TimeSlot(At(11), At(12));

Console.WriteLine("=== 会議室予約 Step 01：TimeSlot ===");
Show(morning, lunch);
Show(morning, afternoon);

try
{
    _ = new TimeSlot(At(15), At(14));
}
catch (ArgumentException ex)
{
    Console.WriteLine($"不正な時間帯は作れない: {ex.Message}");
}

static void Show(TimeSlot a, TimeSlot b) =>
    Console.WriteLine($"{a} と {b} は重なる？ → {(a.Overlaps(b) ? "はい" : "いいえ")}");
