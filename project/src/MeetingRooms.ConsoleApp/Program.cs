using MeetingRooms.Domain;

// Step 03 の動作確認：エンティティ（Room / Reservation）を作り、ID による同一性を試す。
// （画面は「内側の層を呼ぶだけ」。ルールそのものは Domain にある）

// "Asia/Tokyo" が見つからない環境（タイムゾーン情報が入っていない Linux など）では、UTC+9 の時計を自作する。
var tokyo = TimeZoneInfo.TryFindSystemTimeZoneById("Asia/Tokyo", out var found)
    ? found
    : TimeZoneInfo.CreateCustomTimeZone("JST", TimeSpan.FromHours(9), "日本標準時", "日本標準時");

var policy = new ReservationPolicy(
    maxDuration: TimeSpan.FromHours(2),
    businessHours: new BusinessHours(new TimeOnly(9, 0), new TimeOnly(18, 0), tokyo));

var jst = TimeSpan.FromHours(9);
DateTimeOffset At(int hour, int minute = 0) => new(2026, 12, 28, hour, minute, 0, jst);

Console.WriteLine("=== 会議室予約 Step 03：エンティティ ===");
Console.WriteLine();

// ---- 会議室 ----
var roomA = new Room(RoomId.New(), "会議室A", 6);
var roomB = new Room(RoomId.New(), "会議室B", 12);
Console.WriteLine($"部屋：{roomA} / {roomB}");

var idBefore = roomA.Id;
roomA.Rename("会議室A（改装後）");
roomA.ChangeCapacity(8);
Console.WriteLine($"名前と定員を変更：{roomA}　ID は同じ？ → {roomA.Id == idBefore}");
Console.WriteLine();

// ---- 予約の作成 ----
var weekly = Reservation.Create(ReservationId.New(), roomA.Id, new TimeSlot(At(10), At(11)), "週次定例", policy);
Console.WriteLine($"作成：{weekly}（部屋ID {weekly.RoomId.Value.ToString()[..8]}…）");

// 画面は先に Validate で違反をまとめて表示し、Create の例外は「最後の守り」として使う
TryCreate(new TimeSlot(At(16), At(19)), "  ");
TryCreate(new TimeSlot(At(13), At(14)), "打ち合わせ");
Console.WriteLine();

// ---- 時間帯の変更（同一性は保たれる） ----
// 同じ ID で作った別インスタンス（段階3で DB から読み直したときに起きる状況）
var reloaded = Reservation.Create(weekly.Id, weekly.RoomId, weekly.Slot, weekly.Title, policy);
weekly.Reschedule(new TimeSlot(At(14), At(15, 30)), policy);
Console.WriteLine($"時間帯を変更：{weekly}");
Console.WriteLine($"    変更前の別インスタンス（{reloaded.Slot}）と同じ予約？ → {weekly == reloaded}");

try
{
    weekly.Reschedule(new TimeSlot(At(17, 30), At(18, 30)), policy);
}
catch (ReservationRuleException ex)
{
    Console.WriteLine($"変更できません：{ex.Violations[0].Message}　予約は元のまま → {weekly}");
}

void TryCreate(TimeSlot slot, string title)
{
    var violations = Reservation.Validate(slot, title, policy);
    if (violations.Count > 0)
    {
        Console.WriteLine($"{slot} 「{title}」 → 予約できません");
        foreach (var v in violations)
        {
            Console.WriteLine($"    - {v.Message}");
        }

        return;
    }

    var reservation = Reservation.Create(ReservationId.New(), roomB.Id, slot, title, policy);
    Console.WriteLine($"作成：{reservation}");
}
