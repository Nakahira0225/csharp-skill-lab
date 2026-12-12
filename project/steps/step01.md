# Step 01 ソリューションの骨組みと TimeSlot 値オブジェクト

- 段階1 アーキテクチャの土台（第1週 / 2026-12-12）
- 所要時間の目安：**30〜45分**（読むだけなら20分）
- コード：[Step 01 時点のソースコード](https://github.com/Nakahira0225/csharp-skill-lab/tree/08d165eeb42f071278a45148787b217ee995cc9c/project)（初回なので前ステップとの差分はありません）
- 関連する読み物：[001 レイヤードからクリーン/オニオン/ヘキサゴナルへ](../../readings/001-architecture-dependency-direction.md)

## この回で分かること

- 会議室予約アプリのプロジェクト構成と、その依存の向き
- 「時間帯」を値オブジェクト `TimeSlot` にする理由
- 半開区間と、重なり判定の式の導き方
- `record class` / `record struct` / `class` の選び方と、`with` 式の落とし穴
- `DateTimeOffset` を選んだ理由

---

## 1. 今回作ったもの

```
project/
├─ MeetingRooms.slnx            … ソリューション（.NET 10 の新しい XML 形式）
├─ Directory.Build.props        … 全プロジェクト共通の設定
├─ src/
│  ├─ MeetingRooms.Domain/      … 業務ルール（TimeSlot.cs）
│  ├─ MeetingRooms.Application/ … ユースケース（中身は Step 06 ごろ）
│  └─ MeetingRooms.ConsoleApp/  … 動作確認用の画面
└─ tests/
   └─ MeetingRooms.Domain.Tests/ … TimeSlot のテスト（xUnit）
```

```mermaid
flowchart TD
    CON[ConsoleApp] --> APP[Application]
    CON --> DOM[Domain]
    APP --> DOM
    TEST[Domain.Tests] --> DOM
```

### 動かし方

```
cd project
dotnet run --project src/MeetingRooms.ConsoleApp
dotnet test
```

実行結果（抜粋）：

```
2026-12-14 10:00-11:00 と 2026-12-14 10:30-12:00 は重なる？ → はい
2026-12-14 10:00-11:00 と 2026-12-14 11:00-12:00 は重なる？ → いいえ
```

## 2. TimeSlot のコード（要点）

```csharp
public sealed record TimeSlot
{
    public TimeSlot(DateTimeOffset start, DateTimeOffset end)
    {
        if (end <= start) throw new ArgumentException(...);
        Start = start;
        End = end;
    }

    public DateTimeOffset Start { get; }
    public DateTimeOffset End { get; }

    public bool Overlaps(TimeSlot other)
        => Start < other.End && other.Start < End;
}
```

全文は [TimeSlot.cs](../src/MeetingRooms.Domain/TimeSlot.cs) を見てください。

---

## 3. なぜこの設計にしたか

### 3-1. 最初から4プロジェクトに分けた

| 選択肢 | 良い点 | 弱い点 |
|---|---|---|
| 1プロジェクト内でフォルダ分け | ファイル数が少なく始めやすい | 依存の向きをコンパイラが守ってくれない |
| **プロジェクトを分ける（採用）** | `Domain` から外側を参照するとビルドエラーになる | プロジェクトが増え、最初は空のものもある |

1年かけて WPF・Web・DB を足していく前提なので、依存の向きを最初に固定しておく価値が大きいと判断しました。`Application` はまだ空ですが、「ここにユースケースが入る」という置き場所を先に見せる意図です。

### 3-2. 「時間帯」を値オブジェクトにした

`DateTimeOffset start, DateTimeOffset end` の2つの引数のまま扱うと、

- 開始と終了を逆に渡すミスを型で防げない
- 重なり判定のロジックが、使う場所ごとにコピーされる
- 「終了が開始より後」という前提を、毎回どこかで確認する必要がある

という問題が出ます。`TimeSlot` にまとめれば、**正しい時間帯しか存在しない** ことが保証され、重なり判定も1か所に集まります。

### 3-3. 半開区間 [Start, End) にした

会議室予約では「10:00-11:00」の次に「11:00-12:00」を入れられるのが自然です。終了時刻を含まない半開区間にすると、

- 隣り合う予約が重ならない（境界の扱いに特別なコードが要らない）
- 長さが `End - Start` でそのまま求まる

という利点があります。閉区間 [Start, End] にすると「10:59:59 まで」のような不自然な表現が必要になります。

### 3-4. 重なり判定の式は「重ならない条件」の否定から作る

重なるパターン（一部重なる・含む・含まれる・同じ）を全部書こうとすると、漏れが出やすくなります。逆に **重ならない** のは2通りしかありません。

- A が B より完全に前：`A.End <= B.Start`
- A が B より完全に後：`B.End <= A.Start`

この「または」を否定すると（ド・モルガンの法則）、

```
重なる = A.Start < B.End && B.Start < A.End
```

になります。テストでは、重なる5パターンと重ならない3パターンを `[Theory]` で並べ、さらに `a.Overlaps(b)` と `b.Overlaps(a)` の両方を確認して **対称性** も保証しています。

### 3-5. `record class` にした（`record struct` や `class` ではなく）

| 選択肢 | 値の等価性 | 不正な値を防げるか |
|---|---|---|
| `class` | 自分で `Equals` / `GetHashCode` を書く必要がある | ○ |
| `readonly record struct` | 自動 | × `default(TimeSlot)` で Start = End の不正な値が作れてしまう |
| **`sealed record`（採用）** | 自動 | ○ コンストラクターを通らないと作れない |

`struct` は配列の初期化や `default` で **コンストラクターを通らずに** 値ができてしまいます。「終了は開始より後」という不変条件を守りたいので、`record class` を選びました。性能が厳しい場面では struct の利点（ヒープ割り当てがない）が効きますが、予約の件数ならまず問題になりません。

### 3-6. プロパティを `{ get; }` にして `with` を封じた

`record` には `with` 式があります。もし位置指定レコード `record TimeSlot(DateTimeOffset Start, DateTimeOffset End)` で書くと、プロパティは `init` になり、

```csharp
var broken = slot with { End = slot.Start.AddHours(-1) }; // コンストラクターの検証を通らない！
```

のように **検証をすり抜けた値** が作れてしまいます。`with` はコピーしてから `init` セッターで書き換える仕組みだからです。そこでプロパティを `get` のみにし、コンストラクターで検証してから代入しています。値を変えたいときは `new TimeSlot(...)` で作り直します。

### 3-7. `DateTimeOffset` にした

| 型 | 良い点 | 注意点 |
|---|---|---|
| `DateTime` | なじみがある | `Kind`（Local / Utc / Unspecified）が曖昧なまま混ざりやすい |
| **`DateTimeOffset`（採用）** | 「どの瞬間か」が一意に決まる。Web・クラウドでも扱いやすい | 等価性は「瞬間」で比べる（後述） |
| `DateOnly` + `TimeOnly` | 「何日の何時」という業務の表現に近い | 日をまたぐ予約や、比較・計算が書きにくい |

後半で Web API やクラウド（UTC で動くサーバー）に載せることを考え、瞬間が一意に決まる `DateTimeOffset` にしました。

注意点として、`DateTimeOffset` の等価性はオフセットを無視して **同じ瞬間かどうか** で比べます。`10:00(+09:00)` と `01:00(+00:00)` は等しいと判定されます（テスト `オフセットが違っても同じ瞬間なら等しい` で確認しています）。「営業時間内か」の判定では、どのタイムゾーンの壁時計で見るかが問題になるので、Step 02 で扱います。

### 3-8. 不正な値は例外にした

`end <= start` のときは `ArgumentException` を投げます。呼び出し側のプログラムの誤りであって、利用者の入力ミスを日常的に知らせる手段ではない、という位置づけです。利用者の入力エラーを「例外」で返すか「Result 型」で返すかは、第4週の読み物（例外設計と Result 型）で比べます。

---

## 4. 補足：環境まわり

- `Directory.Build.props` で、`net10.0`・nullable 有効・警告をエラー扱い、を全プロジェクトにまとめて設定しています。
- `.github/workflows/build.yml` で、push のたびに Windows 上でビルドとテストが走ります（解説は段階4）。
- テスト名は日本語にしています。テスト結果の一覧が、そのまま仕様の一覧として読めるようにするためです（テスト名の付け方は第3週の読み物で扱います）。

## 5. 次回予告

Step 02 では「利用は2時間まで」「営業時間内のみ」という予約ルールを追加します。このルールを `TimeSlot` 自身に持たせるか、別のクラスに持たせるかを考えます。

---

## 確認クイズ

**Q1.** 半開区間 [Start, End) で表した「13:00-14:00」と「14:00-15:00」は重なりますか？

<details><summary>答え</summary>

**重なりません。** 13:00-14:00 は 14:00 ちょうどを含まないため、共有する時刻がありません。`Start < other.End && other.Start < End` に当てはめると、`13:00 < 15:00`（真）かつ `14:00 < 14:00`（偽）で、結果は偽です。

</details>

**Q2.** 重なり判定 `A.Start < B.End && B.Start < A.End` は、どんな条件を否定して作りましたか？

<details><summary>答え</summary>

「**A が B より完全に前（`A.End <= B.Start`）または A が B より完全に後（`B.End <= A.Start`）**」という「重ならない」条件を否定しました。重なるパターンを列挙するより漏れがありません。

</details>

**Q3.** `TimeSlot` を `readonly record struct` にしなかった一番の理由は何ですか？

<details><summary>答え</summary>

`default(TimeSlot)` や配列の初期化で、**コンストラクターを通らずに** Start = End（どちらも最小値）という不正な値が作れてしまうからです。`record class` ならコンストラクターを通らないとインスタンスができません。

</details>

**Q4.** 位置指定レコード `public sealed record TimeSlot(DateTimeOffset Start, DateTimeOffset End)` に検証を足しただけでは不十分なのはなぜですか？

<details><summary>答え</summary>

位置指定レコードのプロパティは `init` になるため、`slot with { End = ... }` で **コンストラクターの検証を通らずに** 値を書き換えたコピーが作れてしまうからです。今回はプロパティを `get` のみにして `with` で書き換えられないようにしました。

</details>

**Q5.** 次の2つの `TimeSlot` は `Equals` で等しいと判定されますか？
`2026-12-14 10:00-11:00 (+09:00)` と `2026-12-14 01:00-02:00 (+00:00)`

<details><summary>答え</summary>

**等しいと判定されます。** `DateTimeOffset` の等価性はオフセットではなく「同じ瞬間かどうか」で比べるため、日本時間の 10:00 と UTC の 01:00 は同じ値です。

</details>

---

## まとめ（3行）

- Domain / Application / 画面 / テストをプロジェクトで分け、依存の向きをビルドで守る形にした。
- `TimeSlot` は半開区間の値オブジェクトで、重なり判定は「重ならない条件の否定」で作った。
- `record class` ＋ get のみのプロパティで、`default` や `with` による不正な値を防いだ。
