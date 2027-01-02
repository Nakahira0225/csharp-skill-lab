# Step 04 状態遷移：仮予約→確定→キャンセル、キャンセル期限

- 段階1 アーキテクチャの土台（第4週 / 2027-01-02）
- 所要時間の目安：**30〜45分**（読むだけなら20分）
- コード：[Step 04 時点のソースコード](https://github.com/Nakahira0225/csharp-skill-lab/tree/80ba34cfced200b2a4fb1197e04f24abeb0adaff/project) ／ [Step 03 との差分](https://github.com/Nakahira0225/csharp-skill-lab/compare/cab01d86249f...80ba34cfced2)
- 関連する読み物：[004 例外設計と Result 型](../../readings/004-quality-exceptions-and-result.md)、[003 テスト名の付け方と境界値](../../readings/003-testing-names-and-boundaries.md)（2章・5章・6章）

## この回で分かること

- 状態を enum で持ち、状態を変えられるメソッドを絞る書き方
- 「今の状態ではできない」と「期限切れ」を、同じ違反の仕組みで表す方法
- キャンセル期限の境界（ちょうど・1tick 後）をどう決め、どうテストしたか
- 「現在時刻」を引数で受け取る理由
- 状態の表し方（enum／State パターン／状態ごとの型）の比較

---

## 1. 今回作ったもの

| ファイル | 内容 |
|---|---|
| [ReservationStatus.cs](../src/MeetingRooms.Domain/ReservationStatus.cs) | 状態 `ReservationStatus`、操作 `ReservationOperation`、表示名（C# 14 の拡張メンバー） |
| [Reservation.cs](../src/MeetingRooms.Domain/Reservation.cs) | `Status`、`Confirm` / `Cancel`、`CancellationDeadline`、`Reschedule` を仮予約だけに制限 |
| [ReservationPolicy.cs](../src/MeetingRooms.Domain/ReservationPolicy.cs) | `CancellationLeadTime`（確定済みを開始の何時間前までキャンセルできるか）を追加 |
| [ReservationRuleViolation.cs](../src/MeetingRooms.Domain/ReservationRuleViolation.cs) | `NotAllowedInStatus` / `CancellationDeadlinePassed` / `ReservationAlreadyStarted` を追加 |
| テスト | [ReservationLifecycleTests](../tests/MeetingRooms.Domain.Tests/ReservationLifecycleTests.cs) を新規、[ReservationPolicyTests](../tests/MeetingRooms.Domain.Tests/ReservationPolicyTests.cs) に2件追加（合計25ケース追加、全体で95ケース） |
| CI | [build.yml](../../.github/workflows/build.yml) の `actions/checkout` と `actions/setup-dotnet` を v4 → v5 に更新（後述） |

状態遷移は次の3本だけです。

```mermaid
stateDiagram-v2
    [*] --> 仮予約 : Create
    仮予約 --> 確定 : Confirm（開始前）
    仮予約 --> キャンセル済み : Cancel（開始時刻まで）
    確定 --> キャンセル済み : Cancel（開始1時間前まで）
    キャンセル済み --> [*]
    仮予約 --> 仮予約 : Reschedule
```

状態ごとにできる操作：

| 操作 | 仮予約 | 確定 | キャンセル済み |
|---|---|---|---|
| 確定 | ○（開始前） | × | × |
| キャンセル | ○（開始時刻まで） | ○（開始の1時間前まで） | × |
| 時間帯の変更 | ○ | × | × |

使い方：

```csharp
var r = Reservation.Create(id, room.Id, slot, "週次定例", policy); // 仮予約

// 画面は Check で理由を表示し、実行は例外を最後の守りにする（Step 03 と同じ2段構え）
var violations = r.CheckCancel(now, policy);
if (violations.Count == 0)
{
    r.Cancel(now, policy);
}
```

Console の実行結果（抜粋）：

```
9:00 に確定：2027-01-04 14:00-15:00 週次定例［確定］　キャンセル期限 → 13:00
確定後に時間帯を変更 → できません
    - 状態が「確定」の予約に「時間帯の変更」はできません。
13:30 にキャンセル（期限 13:00） → できません
    - キャンセル期限（2027-01-04 13:00）を過ぎています。
Check を飛ばして Confirm → 例外：NotAllowedInStatus　状態 → キャンセル済み
```

---

## 2. なぜこの設計にしたか

### 2-1. 状態は enum、変えられるのは Confirm と Cancel だけ

```csharp
public ReservationStatus Status { get; private set; }
```

setter は private です。外から `r.Status = Confirmed` とは書けず、状態を変える入口は `Confirm` と `Cancel` の2つだけになります。**遷移のルールを1か所に閉じ込める** ためです。

状態の表し方には、ほかにも選択肢があります。

| 方法 | 良い点 | 弱い点 |
|---|---|---|
| **enum ＋ メソッド内で判定（採用）** | 単純。DB に保存しやすい（段階3） | 状態が増えると、各メソッドの `if` / `switch` が増える |
| State パターン（状態ごとのクラス） | 状態ごとの振る舞いがクラスにまとまる | 3状態・3操作では、クラスが増えるわりに得るものが少ない |
| 状態ごとの型（`TentativeReservation` / `ConfirmedReservation`） | 「確定済みに Reschedule」がコンパイルエラーになる | 画面や DB で「どれかの予約」を扱うのが面倒。状態が変わると別のオブジェクトになり、エンティティの同一性と相性が悪い |

State パターンは既習なので細かくは触れませんが、今回は **状態が3つで、状態ごとに違う振る舞いが少ない** ため enum で十分と判断しました。「仮予約の自動失効」「承認待ち」などが増えて `switch` が読みにくくなったら、切り替えを検討します。第7週の読み物（パターンマッチングで状態遷移を書く）では、この `switch` をもっと表にする書き方を扱います。

### 2-2. 確定後は時間帯を変えられない

PROGRESS に残していた宿題「Step 03 の `Reschedule` を状態でどう制限するか」の答えです。

| 案 | 内容 | 考えたこと |
|---|---|---|
| どの状態でも変更可 | 今までどおり | 確定の意味が薄れる。参加者に案内した時刻が黙って変わる |
| 変更すると仮予約に戻す | 確定 → 変更 → 仮予約 | 現実的だが、「変更」が状態も変える隠れた遷移になる |
| **仮予約だけ変更可（採用）** | 確定後はキャンセルして取り直す | ルールが単純。隠れた遷移がない |

2番目の案も十分ありえます。ただ、1つのメソッドが「時間帯を変える」と「状態を戻す」の2つをするのは、読み手の予想を裏切りやすいです。まずは単純な形にして、必要になったら「変更すると仮予約に戻る」という **名前の付いた操作** として足すことにしました。

### 2-3. 「できない理由」は違反の一覧で返す

状態で弾かれた場合も、期限切れの場合も、Step 02 からの `ReservationRuleViolation` で表しました。

```csharp
public sealed record NotAllowedInStatus(ReservationStatus Current, ReservationOperation Operation) : ReservationRuleViolation
public sealed record CancellationDeadlinePassed(DateTimeOffset Deadline) : ReservationRuleViolation
```

「キャンセル済みを確定しようとした」は、一見プログラムの誤り（画面がボタンを出さなければ起きない）に見えます。それでも例外ではなく違反にしたのは、**別の人が先にキャンセルしていた** のように、画面が正しくても起きうるからです（読み物004の1章でいう②）。段階3で複数人が同じ予約を触るようになると、これは日常的に起きます。

`InvalidOperationException` にする案も考えましたが、画面が理由を表示できるよう、型と中身を持つ違反にそろえました。

`CheckReschedule` は、状態で弾いたときは **時間帯のルールを調べません**。確定済みの予約に「3時間は長すぎます」と伝えても、直しようがないからです（テスト `状態で変更できないときは時間帯のルール違反は返さない`）。

### 2-4. キャンセル期限は「状態」と「方針」に分けた

| 決めること | 置き場所 | 理由 |
|---|---|---|
| 確定済みを何時間前までキャンセルできるか（1時間） | `ReservationPolicy.CancellationLeadTime` | 会社の方針。設定で変えたくなる |
| 仮予約なら開始時刻、確定なら方針の時間前 | `Reservation.CancellationDeadline` | 状態によって変わるのは予約自身の知識 |

確定済みのほうが早く締め切られるのは、確定は参加者に案内済みのことが多く、直前の取り消しは他の人の予定に響くためです。仮予約は「枠を押さえているだけ」なので、開始時刻まで取り消せるようにしました。

キャンセル済みの予約の期限は `null` を返します。「キャンセル済みの期限」は意味を持たないので、ありえない値（`DateTimeOffset.MinValue` など）を返すより、**ない** ことを型で表しました。

### 2-5. 境界：「期限ちょうど」はキャンセルできる

| 判定 | 境界ちょうど | 決めた理由 |
|---|---|---|
| キャンセル | **期限ちょうどは可**（`now > deadline` で不可） | 「1時間前まで」と言われたら、ちょうど1時間前は間に合うと受け取るのが自然 |
| 確定 | **開始ちょうどは不可**（`now >= Start` で不可） | 開始した予約を後から確定しても意味がない |

読み物003の5章・6章のとおり、**境界の両側** をテストしました。時刻の最小単位は tick（100ナノ秒）なので、「1つ外側」は `AddTicks(1)` です。

```csharp
public void 確定済みは期限ちょうどまでキャンセルできる()
public void 確定済みは期限を1tick過ぎるとキャンセルできない()
```

`DateTimeOffset` の比較は UTC に直した瞬間で行われるので、`now` が UTC で来ても日本時間で来ても同じ結果になります（テスト `期限の判定は今の時刻のオフセットに左右されない`）。

### 2-6. 「今」は引数で受け取る

```csharp
public void Cancel(DateTimeOffset now, ReservationPolicy policy)
```

メソッドの中で `DateTimeOffset.Now` を読むと、テストで「期限ちょうど」や「1tick 後」を作れません。今回は最も単純な方法として、**呼び出し側が今の時刻を渡す** 形にしました。

| 方法 | 良い点 | 弱い点 |
|---|---|---|
| 中で `DateTimeOffset.Now` | 呼び出しが短い | テストで時刻を固定できない |
| **引数 `now`（採用）** | 依存がなく、テストが簡単。ドメインが時計を持たない | 呼び出し側が毎回渡す |
| `TimeProvider` を受け取る | 標準の抽象（.NET 8 以降）。DI と相性が良い | ドメインのメソッドに基盤寄りの型が入る |

ドメインの内側は「時刻を渡される」だけにして、時計（`TimeProvider`）はユースケース層が持つ、という分担が有力です。Step 07 で実際に比べます。

### 2-7. C# 14 の拡張メンバーで表示名を付けた

```csharp
public static class ReservationStatusDisplay
{
    extension(ReservationStatus status)
    {
        public string DisplayName => status switch { ReservationStatus.Tentative => "仮予約", ... };
    }
}
```

C# 14 から、拡張メソッドだけでなく **拡張プロパティ** も書けるようになりました。`status.DisplayName` と、元から enum にあったかのように書けます。

表示名をドメインに置くかは迷うところです。画面ごとに文言を変えたくなったら、プレゼンテーション層（段階2の WPF）へ移します。今は違反のメッセージで使うので、ドメインに置いています。

### 2-8. CI：actions を v5 に更新

前回の CI で「Node.js 20 は非推奨」という警告が出ていました（失敗ではありません）。GitHub Actions の各アクションは Node.js の上で動いており、古い Node.js のサポートが終わると、そのアクションは動かなくなります。そこで、Node.js 24 で動く `actions/checkout@v5` と `actions/setup-dotnet@v5` に上げました。ワークフローの詳しい解説は段階4（第33週）で行います。

---

## 3. 次回予告

Step 05 では、**同じ部屋で時間帯が重なる予約の禁止** を扱います。`TimeSlot.Overlaps` は Step 01 で作りましたが、「他の予約を知らないと判定できない」ルールを、どのオブジェクトが守るべきか（集約の境界）を考えます。キャンセル済みの予約は重なりの判定から外す、という今回の状態とのつながりも出てきます。

---

## 確認クイズ

**Q1.** 次のうち、Step 04 の時点で **できない** 操作はどれですか？（予約の時間帯は 10:00-11:00、確定済みのキャンセル期限は開始1時間前）
A. 9:59 に仮予約を確定する
B. 10:00 ちょうどに仮予約をキャンセルする
C. 9:00 ちょうどに確定済みの予約をキャンセルする
D. 仮予約を確定したあと、時間帯を 14:00-15:00 に変更する

<details><summary>答え</summary>

**D。** 時間帯を変更できるのは仮予約だけです。確定後に変えたいときは、キャンセルして取り直します。
A は開始前なので確定でき、B は仮予約の期限（開始時刻）ちょうど、C は確定済みの期限（9:00）ちょうどなので、どちらもキャンセルできます。

</details>

**Q2.** 「キャンセル済みの予約を確定しようとした」を、`InvalidOperationException` ではなく違反（`NotAllowedInStatus`）で表しました。その理由として最も適切なものはどれですか？
A. 例外は遅いから
B. 画面が正しく作られていても、別の人が先にキャンセルしていれば起きるから
C. enum を例外のメッセージに入れられないから

<details><summary>答え</summary>

**B。** 他の人の操作によって日常的に起こりうる「想定内の業務上の失敗」なので、画面が理由を表示できる形（違反）にしました。A の性能は副次的な理由にすぎず、C は事実ではありません。

</details>

**Q3.** `CancellationDeadline` は、キャンセル済みの予約に対して何を返しますか？ また、その理由は？

<details><summary>答え</summary>

**`null`** を返します。キャンセル済みの予約には「期限」という考え方がないためです。`DateTimeOffset.MinValue` のような「ありえない値」を返すと、呼び出し側がそれを普通の時刻として扱ってしまう恐れがあります。戻り値を `DateTimeOffset?` にすれば、nullable の警告で「ない場合」の扱いを忘れにくくなります。

</details>

**Q4.** `Cancel` の中で `DateTimeOffset.Now` を読まず、引数 `now` で受け取るようにしました。これで書けるようになったテストの例を1つ挙げてください。

<details><summary>答え</summary>

例：**「確定済みは期限を1tick過ぎるとキャンセルできない」**。`now` に `At(9).AddTicks(1)` を渡せるので、境界の1tick 外側を狙って確かめられます。`DateTimeOffset.Now` を読む実装だと、テストを実行する時刻によって結果が変わってしまいます。

</details>

**Q5.** 確定済みの予約に、3時間（上限2時間を超える）の時間帯で `CheckReschedule` を呼びました。返る違反はいくつで、何ですか？

<details><summary>答え</summary>

**1つ、`NotAllowedInStatus`（確定では時間帯の変更はできない）** だけです。状態で弾いたときは時間帯のルールを調べません。利用者が時間を短くしても変更できないので、「長すぎます」と伝えても役に立たないからです。

</details>

---

## まとめ（3行）

- 状態は enum で持ち、setter を private にして、遷移の入口を `Confirm` と `Cancel` に絞った。確定後の時間帯変更は不可。
- 「今の状態ではできない」「期限切れ」も違反の一覧で返し、画面が理由を表示できるようにした。実行時の例外は最後の守り。
- キャンセル期限は「何時間前か＝方針」と「状態による違い＝予約」に分け、期限ちょうど／1tick 後の両側をテストした。
