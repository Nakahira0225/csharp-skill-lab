# Step 02 予約ルール：2時間まで・営業時間内

- 段階1 アーキテクチャの土台（第2週 / 2026-12-19）
- 所要時間の目安：**30〜45分**（読むだけなら20分）
- コード：[Step 02 時点のソースコード](https://github.com/Nakahira0225/csharp-skill-lab/tree/0510695550f188afbd99f3a0d9d86572642e9a2b/project) ／ [Step 01 との差分](https://github.com/Nakahira0225/csharp-skill-lab/compare/08d165eeb42f...0510695550f1)
- 関連する読み物：[002 record と値の等価性を使いこなす](../../readings/002-modern-csharp-record-equality.md)

## この回で分かること

- 「利用は2時間まで」「営業時間内のみ」というルールを、どのクラスに置くか
- 営業時間を判定するとき、なぜタイムゾーンを持たせる必要があるのか
- ルール違反を「例外」ではなく「違反の一覧」で返した理由
- 違反の種類を record の型で表すと、テストがどう書きやすくなるか

---

## 1. 今回作ったもの

| ファイル | 内容 |
|---|---|
| [BusinessHours.cs](../src/MeetingRooms.Domain/BusinessHours.cs) | 営業時間の値オブジェクト（開始・終了・タイムゾーン） |
| [ReservationPolicy.cs](../src/MeetingRooms.Domain/ReservationPolicy.cs) | 予約ルールのまとめ役。`Check(TimeSlot)` で違反を返す |
| [ReservationRuleViolation.cs](../src/MeetingRooms.Domain/ReservationRuleViolation.cs) | 違反の種類（`DurationTooLong` / `OutsideBusinessHours`） |
| [ReservationPolicyTests.cs](../tests/MeetingRooms.Domain.Tests/ReservationPolicyTests.cs) | テスト20ケース（境界値中心） |

```mermaid
classDiagram
    class ReservationPolicy {
        +MaxDuration TimeSpan
        +BusinessHours BusinessHours
        +Check(TimeSlot) IReadOnlyList~ReservationRuleViolation~
    }
    class BusinessHours {
        +Open TimeOnly
        +Close TimeOnly
        +TimeZone TimeZoneInfo
        +Contains(TimeSlot) bool
    }
    class TimeSlot
    ReservationPolicy --> BusinessHours
    ReservationPolicy ..> TimeSlot : 調べる
    ReservationPolicy ..> ReservationRuleViolation : 返す
```

使い方：

```csharp
var policy = new ReservationPolicy(
    TimeSpan.FromHours(2),
    new BusinessHours(new(9, 0), new(18, 0), tokyo));

var violations = policy.Check(slot);
// 空なら予約できる。違反があれば Message を表示する
```

Console の実行結果（抜粋）：

```
2026-12-14 10:00-12:00 → 予約できます
2026-12-14 16:00-19:00 → 予約できません
    - 利用時間は2時間までです（指定：3時間）。
    - 営業時間（09:00〜18:00）の範囲で指定してください。
2026-12-14 23:00-2026-12-15 01:00 → 予約できません
    - 営業時間（09:00〜18:00）の範囲で指定してください。
```

---

## 2. なぜこの設計にしたか

### 2-1. ルールを TimeSlot に入れなかった

| 置き場所 | 良い点 | 弱い点 |
|---|---|---|
| `TimeSlot` に `IsValidReservation()` を足す | 呼び出しが短い | 「時間帯」という汎用の概念に、会社ごとのルールが混ざる |
| 画面（入力チェック） | すぐ書ける | WPF・Web で同じチェックを書き直すことになる |
| 予約エンティティ（Step 03） | 予約と一緒に守れる | まだ存在しない。ルールの設定値の置き場にも困る |
| **専用のポリシー（採用）** | ルールが1か所に集まり、設定値（2時間、9〜18時）を外から渡せる | クラスが1つ増える |

`TimeSlot` は「10:00〜11:00」という **事実** を表すだけにして、「この会社では2時間まで」という **方針** は `ReservationPolicy` に分けました。上限や営業時間が将来変わっても（部屋ごとに違う、設定ファイルから読む、など）`TimeSlot` には手を入れずに済みます。設定ファイルからの読み込みは第9週の読み物（Options パターン）で扱います。

`ReservationPolicy` は値の等価性で比べる用途がないので、`record` ではなく普通の `class` にしています。

### 2-2. 営業時間にタイムゾーンを持たせた

Step 01 で予告した問題です。`DateTimeOffset` は「瞬間」を表すので、同じ日本時間 9:00 でも、

- `2026-12-14 09:00 +09:00`
- `2026-12-14 00:00 +00:00`（UTC）

のどちらで渡されるかは、呼び出し側の都合で決まります。もし **渡された値のオフセットのまま** 時刻を見ると、UTC で渡された 9:00 は「0時」と判定されてしまいます。後半で Web API やクラウド（サーバーは UTC で動くことが多い）に載せると、まさにこれが起きます。

そこで `BusinessHours` に「どのタイムゾーンの壁時計で判定するか」を持たせ、判定の前に変換しています。

```csharp
var localStart = TimeZoneInfo.ConvertTime(slot.Start, TimeZone);
var localEnd   = TimeZoneInfo.ConvertTime(slot.End, TimeZone);
```

テスト `UTCで渡されても日本時間の壁時計で判定する` で、この性質を確認しています。夏時間のある地域でも、`ConvertTime` がその日のオフセットを使って変換してくれます。

### 2-3. 日をまたぐ時間帯に注意した

「開始が 9:00 以降、終了が 18:00 以前」だけを見ると、**23:00〜翌1:00** は「23:00 ≧ 9:00」「1:00 ≦ 18:00」で内側と判定されてしまいます。時刻だけ（`TimeOnly`）を比べると日付の情報が落ちるからです。

そこで「開始と終了が同じ日であること」を条件に加えました。今回の営業時間は夜をまたがない前提（`Close > Open` をコンストラクターで保証）なので、これで十分です。夜をまたぐ営業時間が必要になったら、判定のしかたごと見直します。

### 2-4. 違反を例外ではなく一覧で返した

| 返し方 | 良い点 | 弱い点 |
|---|---|---|
| 例外を投げる | 呼び忘れても処理が止まる | 最初の違反で止まるので、まとめて知らせられない。入力ミスという「よくあること」に例外は重い |
| `bool` を返す | 単純 | なぜダメなのかが分からない |
| **違反の一覧を返す（採用）** | 全部まとめて画面に出せる。違反の種類ごとに扱いを変えられる | 呼び出し側が結果を見るのを忘れられる |

「16:00〜19:00」のように両方に違反している場合、利用者には2つとも一度に伝えたいので、一覧にしました。一方、`TimeSlot` の「終了は開始より後」は今までどおり例外です。こちらは画面側で防ぐべき **プログラムの誤り** に近いからです。

「結果を見忘れる」という弱点は、Step 07 でエラーの返し方（Result 型など）を整理するときに改めて扱います。

### 2-5. 違反の種類を record の型で表した

```csharp
public abstract record ReservationRuleViolation
{
    public abstract string Message { get; }
}

public sealed record DurationTooLong(TimeSpan Requested, TimeSpan Limit)
    : ReservationRuleViolation
{
    public override string Message => $"利用時間は{Limit.TotalHours:0.##}時間までです…";
}
```

- **種類は型で区別** するので、呼び出し側は `switch` のパターンマッチングで分岐できます（第7週の読み物で扱います）。
- `Message` は計算プロパティなので、等価性の比較に入りません。比べられるのは「型」と「位置指定パラメーターの値」だけです（読み物002の2章）。
- そのおかげで、テストでは型と中身をまとめて1行で確認できます。

```csharp
ReservationRuleViolation expected =
    new DurationTooLong(TimeSpan.FromMinutes(121), TimeSpan.FromHours(2));
Assert.Equal(expected, violation);
```

文字列のエラーコード（`"E001"` など）にする方法もありますが、打ち間違えてもコンパイラが気づかず、違反ごとの追加情報（上限は何時間か）も持たせにくくなります。

### 2-6. テストは境界値を中心にした

| ルール | OK 側の境界 | NG 側の境界 |
|---|---|---|
| 2時間まで | ちょうど120分 | 121分 |
| 営業開始 9:00 | 9:00 開始 | 8:59 開始 |
| 営業終了 18:00 | 18:00 終了 | 18:01 終了、18:00 開始 |
| 日付 | 同じ日 | 23:00〜翌1:00 |

`TimeSlot` が半開区間なので、「18:00 終了」は 18:00 ちょうどを使わない＝営業時間内、と自然に扱えています。テストでは OS のタイムゾーン情報に頼らず、`TimeZoneInfo.CreateCustomTimeZone` で UTC+9 の時計を自作しています。`"Asia/Tokyo"` のような ID は、OS やコンテナによっては見つからないことがあるためです。

---

## 3. 次回予告

Step 03 では、会議室 `Room` と予約 `Reservation` を **エンティティ** として作ります。値オブジェクト（`TimeSlot`）との違いは「ID で同一性を持つこと」です。今回の `ReservationPolicy` を、予約を作るときにどう使うかも決めます。

---

## 確認クイズ

**Q1.** 上限2時間・営業時間 9:00〜18:00 のとき、次のうち予約できるものはどれですか？（複数可）
A. 9:00〜11:00　B. 16:30〜18:00　C. 17:00〜18:01　D. 8:59〜10:00

<details><summary>答え</summary>

**A と B。** A は2時間ちょうどで、9:00 開始も営業時間内です。B は 18:00 ちょうどの終了で、半開区間なので 18:00 自体は使いません。C は1分はみ出し、D は1分早く始まっています。

</details>

**Q2.** `BusinessHours` にタイムゾーンを持たせず、渡された `DateTimeOffset` の時刻をそのまま見た場合、どんな不具合が起きますか？

<details><summary>答え</summary>

**同じ瞬間でも、どのオフセットで渡されたかによって判定が変わります。** たとえば日本時間 9:00 を UTC（`00:00 +00:00`）で渡すと「0時」と見なされ、営業時間外と誤判定されます。サーバーが UTC で動く Web やクラウドで起きやすい問題です。

</details>

**Q3.** 「開始が Open 以降、終了が Close 以前」だけで判定すると、すり抜けてしまう時間帯の例を1つ挙げてください。

<details><summary>答え</summary>

**23:00〜翌1:00 のような、日をまたぐ時間帯** です。時刻だけを見ると 23:00 ≧ 9:00、1:00 ≦ 18:00 で条件を満たしてしまいます。そのため「開始と終了が同じ日」という条件を加えました。

</details>

**Q4.** `ReservationRuleViolation` の `Message` を計算プロパティ（`=>`）にしたことで、record の等価性にどんな影響がありますか？

<details><summary>答え</summary>

**`Message` は比較に含まれません。** 計算プロパティはフィールドを持たないためです。等価性は「型」と、`Requested`・`Limit` などの位置指定パラメーターの値だけで決まります。もし `Message` を `init` プロパティにしていたら、`with` で `Limit` だけ変えたときにメッセージが古いまま残る、という食い違いも起こりえました。

</details>

**Q5.** 予約ルールの違反を、例外ではなく一覧で返した主な理由を2つ挙げてください。

<details><summary>答え</summary>

1. **複数の違反をまとめて利用者に伝えられる**（例外だと最初の1つで止まる）。
2. **入力ミスは日常的に起こるもので、例外で扱うほどの「異常」ではない。**

その代わり、呼び出し側が結果を確認し忘れる危険があり、これは Step 07 で扱います。

</details>

---

## まとめ（3行）

- 「2時間まで・営業時間内」は会社の方針なので、`TimeSlot` ではなく `ReservationPolicy` に分けた。
- 営業時間はタイムゾーンを持ち、現地時刻に変換して判定する。日をまたぐ時間帯も営業時間外にした。
- 違反は record の型で表した一覧で返し、まとめて表示でき、テストでも型と中身を1行で確かめられる。
