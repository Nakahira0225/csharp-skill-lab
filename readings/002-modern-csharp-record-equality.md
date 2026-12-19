# 002 record と値の等価性を使いこなす ― 自動生成の中身と落とし穴

- 分類：モダンC#（第2週 / 2026-12-19）
- 所要時間の目安：**25〜35分**
- 関連する成長型ステップ：[Step 02 予約ルール：2時間まで・営業時間内](../project/steps/step02.md)

## この回で分かること

- `record` を書くと、コンパイラが裏で何を作っているか
- 等価性の比較に「入るもの」と「入らないもの」
- コレクションを持つ record、`with` の浅いコピー、継承した record の落とし穴
- エンティティを record にしない理由と、`record struct` の使いどころ

`record class` と `record struct` の違い、`with` で検証をすり抜ける問題は [Step 01](../project/steps/step01.md) で扱ったので、ここでは「その先」を扱います。

---

## 1. record が自動で作るもの

```csharp
public sealed record Money(decimal Amount, string Currency);
```

この1行から、コンパイラはおおよそ次のものを作ります。

| 生成されるもの | 役割 |
|---|---|
| コンストラクターと `init` プロパティ | 位置指定パラメーターから作られる |
| `Equals(Money?)` / `Equals(object?)` | **すべてのインスタンスフィールド** を比べる |
| `GetHashCode()` | 同じくすべてのフィールドから計算 |
| `==` / `!=` | `Equals` を呼ぶ |
| `EqualityContract` | 「どの型として比べるか」を表す `Type`（継承で効く。後述） |
| `ToString()` / `PrintMembers` | `Money { Amount = 100, Currency = JPY }` の形式 |
| `Deconstruct` | `var (amount, currency) = money;` |
| クローン用メソッド | `with` 式の土台（コピーしてから `init` で上書き） |

ポイントは、等価性の対象が「プロパティ」ではなく **フィールド** だということです。ここから落とし穴が生まれます。

## 2. 比較に入るもの・入らないもの

```csharp
public sealed record Order(string Id, decimal Price)
{
    public decimal Tax => Price * 0.1m;   // 入らない（フィールドがない）
    private string? _cache;               // 入る！（private でもフィールド）
}
```

- **計算プロパティ**（`=>` で書いたもの）はフィールドを持たないので比較されません。今回の Step 02 では、違反メッセージ `Message` をこの形にして、比較から外しています。
- **private フィールドも比較に入ります。** 表示用文字列のキャッシュなどを record に持たせると、「キャッシュ済みかどうか」で等しさが変わってしまいます。キャッシュは record に持たせないのが無難です。

比較には `EqualityComparer<T>.Default` が使われます。つまり、

- `string` は大文字小文字を区別する序数比較（`"ABC"` と `"abc"` は別）
- `double` は `NaN` 同士を等しいとみなす（`==` 演算子とは違う）
- `DateTimeOffset` は「同じ瞬間か」で比べる（オフセットの違いは無視）

「部屋コードは大文字小文字を区別しない」といった業務ルールがあるなら、生成された比較に任せず、値を正規化してから保持するか、`Equals` を自分で書きます。

## 3. 落とし穴①：コレクションを持つ record

```csharp
public sealed record Attendees(List<string> Names);

var a = new Attendees(["佐藤", "鈴木"]);
var b = new Attendees(["佐藤", "鈴木"]);
Console.WriteLine(a == b); // False
```

`List<T>` や配列は **参照** で比べられるため、中身が同じでも等しくなりません。`ImmutableArray<T>` や `IReadOnlyList<T>` に変えても同じです（どちらも要素ごとの比較はしない）。

対策は主に3つです。

| 対策 | 良い点 | 弱い点 |
|---|---|---|
| `Equals` と `GetHashCode` を自分で書く | 型の外に影響しない | 項目を足したときに更新を忘れやすい |
| 要素ごとに比べるコレクション型を自作する | 何度でも再利用できる | 型が1つ増える |
| そもそも record の値にコレクションを入れない | 単純 | 表現できるものが減る |

自分で書く場合は、`virtual bool Equals(Attendees? other)` を定義すると、コンパイラは自動生成をやめてそれを使います。

```csharp
public bool Equals(Attendees? other) =>
    other is not null && Names.SequenceEqual(other.Names);

public override int GetHashCode() =>
    Names.Aggregate(0, (h, n) => HashCode.Combine(h, n));
```

`sealed` の record なら `virtual` は不要です。`GetHashCode` を忘れるとコンパイラが警告を出します。

## 4. 落とし穴②：`with` は浅いコピー

```csharp
var original = new Attendees(["佐藤"]);
var copy = original with { };
copy.Names.Add("鈴木");
Console.WriteLine(original.Names.Count); // 2
```

`with` はフィールドをそのままコピーするだけなので、リストは **同じインスタンスを共有** します。値オブジェクトの中に変更できるもの（`List<T>`、配列、可変なクラス）を入れると、不変のつもりが壊れます。

値オブジェクトに持たせるのは、`string`・数値・`DateTimeOffset`・他の値オブジェクトなど **変更できないもの** に限る、と決めておくと安全です。

## 5. 落とし穴③：継承した record の等価性

```csharp
public record Violation(string Code);
public sealed record TooLong(string Code, TimeSpan Limit) : Violation(Code);

Violation a = new Violation("X");
Violation b = new TooLong("X", TimeSpan.FromHours(2));
Console.WriteLine(a == b); // False
```

基底クラスのプロパティが同じでも、**型が違えば等しくなりません**。生成された `Equals` が `EqualityContract`（実際の型）を最初に比べるからです。これは「意図どおり」で、`Point(1, 2)` と `ColorPoint(1, 2, Red)` を等しいとみなす事故を防いでいます。

Step 02 の「予約ルール違反」はこの性質を利用しています。

```mermaid
classDiagram
    class ReservationRuleViolation {
        <<abstract>>
        +Message string
    }
    class DurationTooLong {
        +Requested TimeSpan
        +Limit TimeSpan
    }
    class OutsideBusinessHours {
        +Hours BusinessHours
    }
    ReservationRuleViolation <|-- DurationTooLong
    ReservationRuleViolation <|-- OutsideBusinessHours
```

- 違反の種類は **型** で区別し、テストでは `Assert.Equal(new DurationTooLong(...), actual)` のように型と中身をまとめて確認できる
- 末端の型は `sealed` にしておく（さらに派生されて等価性が複雑になるのを防ぐ）

継承は「種類を表す閉じた階層」くらいにとどめ、深い継承ツリーを record で作るのは避けたほうが読みやすくなります。

## 6. エンティティを record にしない理由

record の等価性は「中身が全部同じなら同じ」です。一方、エンティティ（たとえば予約）は **ID が同じなら同じもの** で、状態（仮予約 → 確定）が変わっても同一人物ならぬ同一予約です。

| | 値オブジェクト | エンティティ |
|---|---|---|
| 同一性 | 中身がすべて同じ | ID が同じ |
| 変更 | しない（作り直す） | 状態が変わる |
| C# の向き不向き | `record` がぴったり | `class`（ID で等価性を定義するか、参照のまま） |

エンティティを record にすると、

- 状態が変わるたびに「別物」と判定され、`HashSet` や `Dictionary` のキーにしたときに見失う
- ORM（EF Core）は、追跡中のオブジェクトを参照の同一性で見分ける場面があり、値の等価性と相性が悪い

といった問題が起きます。来週の Step 03 で `Room` と `Reservation` を作るときに、この区別を実際のコードで確認します。

## 7. `record struct` の使いどころ

`record struct` は `default` でコンストラクターを通らない値ができる、という弱点がありました（Step 01）。逆に言えば、**どんな値でも不正にならない小さな型** には向いています。

- 例：`readonly record struct Point(int X, int Y)`、座標や寸法など
- 強く型付けした ID（`readonly record struct RoomId(Guid Value)`）もよく使われます。`Guid.Empty` の扱いだけは決めておく必要があります

`readonly` を付け忘れると可変な struct になり、コピーのたびに思わぬ値の食い違いが起きるので、基本は `readonly record struct` と書きます。

## 8. 迷ったときの判断の流れ

```mermaid
flowchart TD
    A[作りたい型] --> B{ID で同一性を判断する？}
    B -- はい --> E[class<br/>エンティティ]
    B -- いいえ --> C{守るべき不変条件がある？<br/>例：終了 > 開始}
    C -- はい --> D[sealed record class<br/>get のみ＋コンストラクターで検証]
    C -- いいえ --> F{小さくて、default でも困らない？}
    F -- はい --> G[readonly record struct]
    F -- いいえ --> D
```

---

## 考えてみよう（任意）

手元のコードで、`Equals` と `GetHashCode` を手書きしているクラスを1つ探してください。それを record に置き換えたとき、比較に入るフィールドが変わらないか（キャッシュや private フィールドが混ざっていないか）を確かめると、この回の内容が実感できます。

## まとめ（3行）

- record の等価性は「すべてのインスタンスフィールド」が対象。計算プロパティは入らず、private フィールドは入る。
- コレクションは参照比較で、`with` は浅いコピー。値オブジェクトには変更できないものだけを持たせる。
- 継承した record は型が違えば等しくならない。エンティティは ID で同一性を持つので record にしない。
