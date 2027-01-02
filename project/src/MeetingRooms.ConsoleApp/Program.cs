using MeetingRooms.Domain;

// Step 04 の動作確認：予約の状態遷移（仮予約 → 確定 → キャンセル済み）とキャンセル期限。
// （画面は「内側の層を呼ぶだけ」。ルールそのものは Domain にある）

// "Asia/Tokyo" が見つからない環境（タイムゾーン情報が入っていない Linux など）では、UTC+9 の時計を自作する。
var tokyo = TimeZoneInfo.TryFindSystemTimeZoneById("Asia/Tokyo", out var found)
    ? found
    : TimeZoneInfo.CreateCustomTimeZone("JST", TimeSpan.FromHours(9), "日本標準時", "日本標準時");

var policy = new ReservationPolicy(
    maxDuration: TimeSpan.FromHours(2),
    businessHours: new BusinessHours(new TimeOnly(9, 0), new TimeOnly(18, 0), tokyo),
    cancellationLeadTime: TimeSpan.FromHours(1));

var jst = TimeSpan.FromHours(9);
DateTimeOffset At(int hour, int minute = 0) => new(2027, 1, 4, hour, minute, 0, jst);

Console.WriteLine("=== 会議室予約 Step 04：状態遷移とキャンセル期限 ===");
Console.WriteLine("（キャンセル期限：仮予約は開始時刻まで、確定済みは開始1時間前まで）");
Console.WriteLine();

var room = new Room(RoomId.New(), "会議室A", 6);

// ---- 1. 仮予約 → 時間帯の変更 → 確定 ----
var weekly = Reservation.Create(ReservationId.New(), room.Id, new TimeSlot(At(10), At(11)), "週次定例", policy);
Console.WriteLine($"作成：{weekly}");

weekly.Reschedule(new TimeSlot(At(14), At(15)), policy);
Console.WriteLine($"仮予約のうちに時間帯を変更：{weekly}");

weekly.Confirm(now: At(9));
Console.WriteLine($"9:00 に確定：{weekly}　キャンセル期限 → {weekly.CancellationDeadline(policy):HH:mm}");

// 確定後は時間帯を変えられない。画面は Check で理由を表示する
Show("確定後に時間帯を変更", weekly.CheckReschedule(new TimeSlot(At(16), At(17)), policy));
Console.WriteLine();

// ---- 2. キャンセル期限 ----
Show("13:30 にキャンセル（期限 13:00）", weekly.CheckCancel(now: At(13, 30), policy));

var review = Reservation.Create(ReservationId.New(), room.Id, new TimeSlot(At(16), At(17)), "設計レビュー", policy);
Show($"{review} を 15:30 にキャンセル", review.CheckCancel(now: At(15, 30), policy));
review.Cancel(now: At(15, 30), policy);
Console.WriteLine($"    → {review}");
Console.WriteLine();

// ---- 3. 終点からは動かない ----
Show("キャンセル済みを確定", review.CheckConfirm(now: At(15, 40)));

try
{
    // Check を飛ばして直接呼んでも、例外で止まり状態は変わらない（最後の守り）
    review.Confirm(now: At(15, 40));
}
catch (ReservationRuleException ex)
{
    Console.WriteLine($"Check を飛ばして Confirm → 例外：{ex.Violations[0].GetType().Name}　状態 → {review.Status.DisplayName}");
}

static void Show(string label, IReadOnlyList<ReservationRuleViolation> violations)
{
    if (violations.Count == 0)
    {
        Console.WriteLine($"{label} → できます");
        return;
    }

    Console.WriteLine($"{label} → できません");
    foreach (var v in violations)
    {
        Console.WriteLine($"    - {v.Message}");
    }
}
