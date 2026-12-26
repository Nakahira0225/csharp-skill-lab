# Step 03 エンティティ：Room と Reservation

- 段階1 アーキテクチャの土台（第3週 / 2026-12-26）
- 所要時間の目安：**30〜45分**（読むだけなら20分）
- コード：[Step 03 時点のソースコード](https://github.com/Nakahira0225/csharp-skill-lab/tree/cab01d86249f612f52850190da4153e765eba2e5/project) ／ [Step 02 との差分](https://github.com/Nakahira0225/csharp-skill-lab/compare/0510695550f1...cab01d86249f)
- 関連する読み物：[003 テスト名の付け方と境界値](../../readings/003-testing-names-and-boundaries.md)、[002 record と値の等価性](../../readings/002-modern-csharp-record-equality.md)（6章・7章）

## この回で分かること

- エンティティの等価性を「ID が同じなら同じ」にする書き方と、その注意点
- `Guid` をそのまま使わず、`RoomId` のような型付きの ID にする理由
- 予約が部屋を **オブジェクトではなく ID で** 参照する理由
- private コンストラクター＋`Create` で「不正な予約を存在させない」作り方と、Step 02 の「違反の一覧」との組み合わせ方

---

## 1. 今回作ったもの

| ファイル | 内容 |
|---|---|
| [Entity.cs](../src/MeetingRooms.Domain/Entity.cs) | エンティティの基底クラス（ID による等価性） |
| [Ids.cs](../src/MeetingRooms.Domain/Ids.cs) | `RoomId` / `ReservationId`（`readonly record struct`） |
| [Room.cs](../src/MeetingRooms.Domain/Room.cs) | 会議室。名前と定員を持ち、変更できる |
| [Reservation.cs](../src/MeetingRooms.Domain/Reservation.cs) | 予約。`Validate` / `Create` / `Reschedule` |
| [ReservationRuleException.cs](../src/MeetingRooms.Domain/ReservationRuleException.cs) | ルール違反のまま作成・変更しようとしたときの例外 |
| [ReservationRuleViolation.cs](../src/MeetingRooms.Domain/ReservationRuleViolation.cs) | 違反の種類に `TitleRequired` / `TitleTooLong` を追加 |
| テスト | [IdentityTests](../tests/MeetingRooms.Domain.Tests/IdentityTests.cs)、[RoomTests](../tests/MeetingRooms.Domain.Tests/RoomTests.cs)、[ReservationTests](../tests/MeetingRooms.Domain.Tests/ReservationTests.cs)（合計36ケース追加、全体で70ケース） |

```mermaid
classDiagram
    class Entity~TId~ {
        +Id TId
        +Equals(object) bool
    }
    class Room {
        +Name string
        +Capacity int
        +Rename(string)
        +ChangeCapacity(int)
    }
    class Reservation {
        +RoomId RoomId
        +Slot TimeSlot
        +Title string
        +Validate(slot, title, policy) 違反の一覧
        +Create(id, roomId, slot, title, policy) Reservation
        +Reschedule(TimeSlot, ReservationPolicy)
    }
    Entity <|-- Room
    Entity <|-- Reservation
    Reservation --> RoomId : ID で参照
    Reservation --> TimeSlot
    Reservation ..> ReservationPolicy : 作成・変更時に使う
```

使い方：

```csharp
var room = new Room(RoomId.New(), "会議室A", 6);

// 画面はまず Validate で違反をまとめて表示する
var violations = Reservation.Validate(slot, title, policy);

// 問題なければ作成（違反があれば ReservationRuleException）
var r = Reservation.Create(ReservationId.New(), room.Id, slot, title, policy);
```

Console の実行結果（抜粋）：

```
名前と定員を変更：会議室A（改装後）（定員8名）　ID は同じ？ → True
2026-12-28 16:00-19:00 「  」 → 予約できません
    - 件名を入力してください。
    - 利用時間は2時間までです（指定：3時間）。
    - 営業時間（09:00〜18:00）の範囲で指定してください。
時間帯を変更：2026-12-28 14:00-15:30 週次定例
    変更前の別インスタンス（2026-12-28 10:00-11:00）と同じ予約？ → True
```

---

## 2. なぜこの設計にしたか

### 2-1. エンティティの等価性を ID にした

読み物002の6章のとおり、エンティティは「中身が全部同じなら同じ」ではなく「**ID が同じなら同じ**」です。C# でこれを表す方法は3つあります。

| 方法 | 良い点 | 弱い点 |
|---|---|---|
| 何もしない（参照の等価性） | 書くことがない。EF Core の追跡とも素直に合う | DB から読み直した同じ予約が「別物」になる |
| 各クラスで `Equals` を書く | 依存がない | 同じコードを何度も書く。書き忘れ・食い違いが起きる |
| **基底クラス `Entity<TId>`（採用）** | 1か所に書ける。`==` と `Equals` の意味を揃えられる | 継承を1つ使う |

基底クラスでは、次の3点に気をつけています。

```csharp
return other.GetType() == GetType()
    && EqualityComparer<TId>.Default.Equals(Id, other.Id);
```

- **型が違えば等しくない**：将来、別のエンティティが同じ型の ID を使っても混ざらない
- **`GetHashCode` は ID だけから計算**：ID は変わらないので、名前や定員を変えても `HashSet` から見失わない（テスト `状態を変えてもHashSetから見失わない`）
- **`==` も ID で比べる**：`Equals` は ID、`==` は参照、と意味が分かれていると読み手が迷うため

**注意点**：ID が同じなら「状態が違っても等しい」ので、`Assert.Equal(before, after)` では **状態の変化を確かめられません**。状態はプロパティを1つずつ確かめます。

### 2-2. ID を型付きにした

```csharp
public readonly record struct RoomId { public Guid Value { get; } ... }
```

`Guid` のままだと、次の取り違えをコンパイラが見つけられません。

```csharp
Reservation.Create(roomId, reservationId, ...);   // 引数の順番を間違えた
```

型を分けておけば、これはコンパイルエラーです。読み物002の7章で触れた「小さくて、値で比べたい型」なので `readonly record struct` にしました。

| 決めたこと | 理由 |
|---|---|
| `Guid.Empty` はコンストラクターで拒否 | 「ID を入れ忘れた」状態を早く見つけるため。ただし `default(RoomId)` だけは struct なので防げない |
| `New()` は `Guid.CreateVersion7()` | 先頭に時刻が入り、払い出した順に並ぶ Guid（.NET 9 以降）。段階3で DB の主キーにするときに扱いやすい |
| `int` の連番にしなかった | 連番は DB に保存するまで決まらない。ドメインで先に ID を決められるほうが、テストも組み立ても簡単 |

### 2-3. 予約は部屋を ID で参照する

```csharp
public RoomId RoomId { get; }     // Room ではなく RoomId
```

`Reservation.Room` のように **オブジェクトで持つ** 方法もあります。画面で部屋名を出すのには便利です。それでも ID にしたのは、次の理由からです。

- **変更の単位を分けたい**：予約を変更する処理が、うっかり部屋の名前まで変えられる形にしたくない
- **読み込む範囲を小さくしたい**：段階3で DB から予約を読むたびに、部屋も一緒に読み込む必要がなくなる
- **ライフサイクルが違う**：部屋は何年も使われ、予約は日々作られて消える

これは来週以降の「集約」の考え方の入り口です。Step 05 で「同じ部屋の重なり禁止をどこで守るか」を考えるときに、この判断が効いてきます（第6週の読み物でも詳しく扱います）。画面で部屋名を出したいときは、ユースケース層（Step 06）で ID から部屋を引いて組み合わせます。

### 2-4. private コンストラクターと Create

新しい予約は `Reservation.Create` からしか作れません。作成時にルールを調べ、違反があれば例外にするので、**ルール違反の予約はそもそも存在できません**。

では、Step 02 で「入力ミスは例外ではなく一覧で返す」と決めたこととどう両立させるか。今回は **2段構え** にしました。

```mermaid
flowchart LR
    U[利用者の入力] --> V["Validate<br/>違反の一覧を返す"]
    V -- 違反あり --> M[画面にまとめて表示]
    V -- 違反なし --> C["Create<br/>もう一度確かめて作成"]
    C -- それでも違反 --> E["ReservationRuleException<br/>（画面のチェック漏れ＝プログラムの誤り）"]
```

| 方法 | 良い点 | 弱い点 |
|---|---|---|
| public コンストラクターで例外 | 単純 | 違反をまとめて表示するには、画面側で同じチェックを書くことになる |
| `TryCreate(out …, out …)` | 例外を使わない | `out` が2つになり、呼び出しが読みにくい |
| Result 型を返す | 違反を見落としにくい | まだ作っていない（Step 07 で検討） |
| **`Validate` ＋ `Create`（採用）** | 画面は一覧で表示でき、ドメインは不正な予約を作らせない | チェックが2回走る。呼び出し側が `Validate` を飛ばすこともできる |

チェックが2回走る無駄は、今の規模なら問題になりません。来週の読み物（例外設計と Result 型）を読んだうえで、Step 07 でこの形を見直します。

なお、`Create` は **新しく作るとき** の入口です。段階3で DB から予約を読み直すときには、ルールを当て直しません。ルール（たとえば上限2時間）が後から変わっても、過去に正しく作られた予約は有効なままにしたいからです。その経路は段階3で別に用意します。

ID を `Create` の中で作らず **引数で受け取る** のは、テストで固定の ID を渡せるようにするためと、ID の作り方（Guid v7、DB の採番など）を呼び出し側が決められるようにするためです。

### 2-5. 件名のルールは Reservation、時間帯のルールは ReservationPolicy

| ルール | 置き場所 | 理由 |
|---|---|---|
| 件名は必須・50文字まで | `Reservation` | 予約というデータが常に満たす形の条件。会社の方針で変わるものではなく、DB の列の長さとも結びつく |
| 2時間まで・営業時間内 | `ReservationPolicy` | 会社の方針。設定で変えたくなる |

件名の文字数は `string.Length`（UTF-16 のコード単位）で数えます。「𠮷」や絵文字は2文字以上と数えられますが、DB の列の長さと揃えることを優先しました。この決定は、読み物003の8章とテスト `サロゲートペアの文字は2文字として数える` に残しています。

### 2-6. Room の不正な値は例外にした

`Room` は名前が空・31文字以上、定員が0人以下なら例外です。予約と扱いが違うのは、部屋の登録は **管理者が行うまれな操作** で、画面側で防ぐべきプログラムの誤りに近いと考えたからです。もし管理画面で入力ミスをまとめて表示したくなったら、予約と同じように `Validate` を足します。

### 2-7. テストで意識したこと

読み物003の内容を、そのまま使っています。

- 名前は「〈条件〉なら〈結果〉」：`件名が51文字なら文字数超過の違反`
- 境界の両側：件名50文字/51文字、部屋名30文字/31文字、定員1人/0人
- 前後の空白（**全角スペース** も）を除いてから数える
- **変更に失敗したら元のまま**：`不正な名前への変更は拒否され元の名前のまま`、`変更後の時間帯がルール違反なら変更されない`
- Step 02 の上限チェックにも、**1tick 超え** のテストを追加

複数のテストクラスで使う時刻・ポリシー・固定 ID は [TestData.cs](../tests/MeetingRooms.Domain.Tests/TestData.cs) にまとめ、`using static` で読み込んでいます。

---

## 3. 次回予告

Step 04 では、予約に **状態**（仮予約 → 確定 → キャンセル）と **キャンセル期限** を加えます。「確定済みの予約は時間帯を変えられるか？」のように、今回の `Reschedule` も状態によって振る舞いが変わるようになります。

---

## 確認クイズ

**Q1.** `Room` を `record` ではなく `Entity<RoomId>` を継承した `class` にしました。もし `record` にしていたら、次のコードはどうなりますか？

```csharp
HashSet<Room> rooms = [room];
room.Rename("大会議室");
rooms.Contains(room);   // ?
```

<details><summary>答え</summary>

**`false` になる可能性が高い** です（`Rename` できるよう、名前を書き換えられる形の record にしたとして）。record の `GetHashCode` は全フィールドから計算されるので、名前を変えるとハッシュ値が変わり、`HashSet` は別の場所を探してしまいます。`Entity<TId>` では ID だけからハッシュ値を作るので、状態を変えても見失いません。

</details>

**Q2.** `RoomId` と `ReservationId` を、どちらも `Guid` のままにした場合に起きやすい不具合を1つ挙げてください。

<details><summary>答え</summary>

**引数の取り違えがコンパイルエラーにならない** ことです。たとえば `Create(reservationId, roomId, …)` の順番を逆にしても、どちらも `Guid` なのでそのままビルドが通り、実行して初めて（あるいは本番で）気づきます。

</details>

**Q3.** `Reservation` が部屋を `Room` オブジェクトではなく `RoomId` で持つ理由として、**当てはまらない** ものはどれですか？
A. 予約の変更処理から、部屋の状態を変えられないようにするため
B. DB から予約を読むたびに部屋まで読み込まなくて済むようにするため
C. 部屋名を画面に表示できないようにするため
D. 部屋と予約ではライフサイクルが違うため

<details><summary>答え</summary>

**C。** 部屋名は表示できます。ユースケース層（Step 06）で `RoomId` から部屋を引いて組み合わせればよく、表示を禁止する意図はありません。

</details>

**Q4.** `Reservation.Validate` と `Reservation.Create` の両方でルールを調べています。画面が `Validate` を呼ばずにいきなり `Create` を呼び、件名が空だった場合はどうなりますか？

<details><summary>答え</summary>

**`ReservationRuleException` が投げられ、予約は作られません。** 例外の `Violations` に `TitleRequired` が入っています。`Validate` は「画面が違反をまとめて表示するため」、`Create` の中のチェックは「それをすり抜けても不正な予約を作らせないため」の最後の守りです。

</details>

**Q5.** `Assert.Equal(before, after)` で「時間帯を変更したら `Slot` が変わった」ことを確かめようとしました。このテストの問題点は何ですか？

<details><summary>答え</summary>

**時間帯が変わっていなくても通ってしまう** ことです。エンティティの等価性は ID で決まるので、`before` と `after` は状態に関係なく等しいと判定されます。状態の変化は `Assert.Equal(newSlot, after.Slot)` のように、プロパティを直接確かめます。

</details>

---

## まとめ（3行）

- エンティティは `Entity<TId>` で「ID が同じなら同じ」にし、ID は型付きの `readonly record struct` で取り違えを防いだ。
- 予約は部屋を ID で参照し、変更の単位と読み込む範囲を小さく保った（集約の入り口）。
- 画面は `Validate` で違反をまとめて表示し、`Create` は不正な予約を作らせない最後の守りにした。
