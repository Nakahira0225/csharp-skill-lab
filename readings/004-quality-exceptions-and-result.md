# 004 例外設計と Result 型 ― 「失敗」を3種類に分けて、表し方を選ぶ

- 分類：実務品質（第4週 / 2027-01-02）
- 所要時間の目安：**25〜35分**
- 関連する成長型ステップ：[Step 04 状態遷移：仮予約→確定→キャンセル、キャンセル期限](../project/steps/step04.md)

## この回で分かること

- 「失敗」を3種類に分けると、例外にすべきものとそうでないものが見分けやすくなること
- 例外を業務の分岐に使うと、何が困るのか
- Result 型の最小の形と、その弱点
- 例外を投げる・捕まえるときの実務上の作法（投げ直し、独自例外、捕まえる場所）
- 会議室予約ではどう使い分けていて、Step 07 で何を見直すのか

`try` / `catch` / `finally` の書き方は知っている前提で、「どこで何を使うか」を扱います。

---

## 1. 失敗を3種類に分ける

「エラー処理をどうするか」で迷うときは、たいてい性質の違う失敗を1つの方法で扱おうとしています。まず分けます。

| 種類 | 例 | 起きる頻度 | 誰が直すか |
|---|---|---|---|
| ① プログラムの誤り | null を渡した、範囲外の引数、呼び出し順の間違い | 本来は0回 | 開発者（コードを直す） |
| ② 想定内の業務上の失敗 | 件名が空、キャンセル期限切れ、部屋が埋まっている | 日常的 | 利用者（入力や操作を変える） |
| ③ 環境の失敗 | DB に繋がらない、ネットワーク切断、ディスク満杯 | ときどき | 運用（再試行・復旧） |

この表の「誰が直すか」が、表し方を決める手がかりになります。

- ① は **例外** が向いています。その場で直せる人はいないので、大きな音を立てて止まり、ログに残すのが正解です。
- ② は **戻り値**（違反の一覧、Result 型など）が向いています。呼び出し元（画面）が、利用者に理由を伝えて次の操作を促す必要があります。
- ③ は基本的に **例外** のまま扱います。ただし「再試行する」「縮退して動く」などの方針を決め、捕まえる場所をはっきりさせます（リトライは第34週の読み物で扱います）。

```mermaid
flowchart TD
    A[失敗が起きた] --> B{呼び出し元が<br/>その場で対処できる？}
    B -- いいえ --> C{コードの誤り？}
    C -- はい --> D["① 例外<br/>ArgumentException など"]
    C -- いいえ --> E["③ 例外<br/>境界で捕まえて再試行・通知"]
    B -- はい --> F["② 戻り値<br/>違反の一覧 / Result"]
```

## 2. 例外が向いている場面

例外の良さは、**途中の層が何も書かなくても、失敗が上まで確実に届く** ことです。

```csharp
public Room(RoomId id, string name, int capacity) : base(id)
{
    ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
    ...
}
```

定員0の部屋を作ろうとするのは、画面の入力チェック漏れ＝プログラムの誤りです。ここで戻り値を返しても、呼び出し元がそれを見落とせば不正な部屋が生まれます。例外なら見落としようがありません。

.NET 8 以降は、こうしたガード句のための `ThrowIf` 系メソッドが揃っています。

| メソッド | 用途 |
|---|---|
| `ArgumentNullException.ThrowIfNull(x)` | null チェック |
| `ArgumentException.ThrowIfNullOrWhiteSpace(s)` | 空文字・空白のみ |
| `ArgumentOutOfRangeException.ThrowIfNegative(n)` / `ThrowIfLessThan(n, min)` など | 範囲 |
| `ObjectDisposedException.ThrowIf(disposed, this)` | 破棄後の使用 |

引数名は `CallerArgumentExpression` で自動的に入るので、`nameof` を書く必要もありません。

## 3. 例外を業務の分岐に使うと困ること

逆に、② の業務上の失敗を例外で表すと、次のことが起きます。

**(1) シグネチャに現れない**

```csharp
public void Cancel(DateTimeOffset now, ReservationPolicy policy)
```

この宣言からは「期限切れなら `ReservationRuleException` が飛ぶ」ことが読み取れません。C# には Java のような検査例外（throws 宣言）がないので、XML コメントを読むか、実装を開くしかありません。呼び出し側が catch を書き忘れても、コンパイラは何も言いません。

**(2) try/catch が業務の流れの中に入り込む**

```csharp
try
{
    reservation.Cancel(now, policy);
    ShowMessage("キャンセルしました");
}
catch (ReservationRuleException ex)
{
    ShowMessage(ex.Violations[0].Message);   // ← 日常の分岐がここに
}
```

「キャンセルできなかった」は日常的に起きる分岐なのに、異常系の構文で書くことになります。try の範囲が広がると、**別の原因の同じ型の例外** まで同じ扱いで握ってしまう危険も出ます。

**(3) 重い**

例外を投げると、スタックトレースの収集や巻き戻しが走ります。.NET 9 で例外処理はかなり速くなりましたが、それでも通常の `return` とは桁が違います。とはいえ、これは2番目の理由です。1秒に何千回も起きる失敗でなければ、性能より (1)(2) の読みやすさの問題のほうが大きいです。

## 4. Result 型の最小の形

② を戻り値で表す代表的な方法が **Result 型** です。「成功して値を持つ」か「失敗して理由を持つ」かの、どちらか一方を表します。

```csharp
public abstract record Result<T>
{
    private Result() { }   // 派生を下の2つに限る

    public sealed record Ok(T Value) : Result<T>;
    public sealed record Fail(IReadOnlyList<ReservationRuleViolation> Errors) : Result<T>;
}
```

使う側は、パターンマッチングで両方を扱います。

```csharp
var result = Reservation.TryCreate(id, roomId, slot, title, policy);

var message = result switch
{
    Result<Reservation>.Ok ok => $"作成：{ok.Value}",
    Result<Reservation>.Fail fail => string.Join(" ", fail.Errors.Select(e => e.Message)),
    _ => throw new UnreachableException(),
};
```

戻り値の型が `Result<Reservation>` なので、**失敗しうることがシグネチャに現れます**。`ok.Value` は `Ok` の中でしか取り出せないので、失敗を確かめずに値を使うこともできません。

> C# 14 / .NET 10 の時点では、言語に標準の判別共用体（「このどれか1つ」を表す型）はまだありません。上の「private コンストラクター＋入れ子の sealed record」は、それを自前で近似する書き方です。そのため `switch` の最後に `_` の腕が必要になります（コンパイラは派生がこの2つだけだと知らないため）。言語への追加は議論が続いているので、入れば書き方はもっと簡単になります。

## 5. Result 型の弱点

良いことばかりではありません。導入前に知っておきたい点です。

| 弱点 | 内容 |
|---|---|
| 伝播が冗長 | 失敗を上に返すには、層ごとに `if (r is Fail f) return f;` を書く。例外なら何も書かずに届く |
| 書き方が広がる | `Map` / `Bind` でつなぐ関数型の書き方まで入れると、読めるメンバーが限られる |
| 例外は消えない | DB 切断（③）やバグ（①）は例外のまま。「Result を使えば例外は不要」ではない |
| 選択肢が多い | 自作、FluentResults、ErrorOr、OneOf など。チームで1つに決めないと混ざる |
| 既存 API と合わない | .NET の標準ライブラリは例外が前提。境界で変換が要る |

特に3つ目は誤解されやすい点です。Result 型は **② のための道具** であって、① と ③ は引き続き例外で扱います。全部を Result にしようとすると、`ArgumentNullException` を返すべき場所でまで Result を返し、呼び出し元の `if` が増えるだけになります。

## 6. 表し方の選択肢を並べる

② の表し方は Result 型だけではありません。

| 方法 | 例 | 向いている場面 |
|---|---|---|
| `bool` ＋ `out` | `int.TryParse(s, out var n)` | 失敗の理由が1種類で、説明が要らない |
| null を返す | `FindById(id)` が見つからなければ null | 「ない」ことが唯一の失敗。nullable 参照型で見落としを防ぐ |
| 違反の一覧 | `Validate(...)` が `IReadOnlyList<…>` を返す | 事前チェック。理由を全部まとめて見せたい |
| Result 型 | `TryCreate(...)` が `Result<T>` を返す | 成功時に値を返し、失敗時は理由を返したい |
| 例外 | `Create(...)` が違反時に投げる | 事前チェック済みのはずの「最後の守り」 |

「理由が要らないなら `TryXxx`、理由が要るなら Result か一覧」と考えると、かなり絞れます。

## 7. 例外を投げる・捕まえるときの作法

ここからは、例外を使うと決めた場所での実務の注意点です。

### 7-1. 投げ直しは `throw;`

```csharp
catch (DbException ex)
{
    logger.LogError(ex, "予約の保存に失敗");
    throw;        // ○ 元のスタックトレースを保つ
    // throw ex;  // × スタックトレースがここから始まり、原因の場所が消える
}
```

別の例外に包み直すときは、**元の例外を InnerException に入れます**（`throw new XxxException("…", ex);`）。

### 7-2. 独自の例外型は「捕まえて分岐したい人がいるとき」だけ

独自の例外を作る価値があるのは、呼び出し元が **その型で catch して別の処理をしたい** ときです。そうでなければ、既存の型（`ArgumentException`、`InvalidOperationException` など）で足ります。

会議室予約の `ReservationRuleException` は、違反の一覧（`Violations`）を運ぶために作りました。画面が最後の守りに引っかかったとき、違反の内容を表示に使えるからです。

### 7-3. 捕まえる場所は「境界」に寄せる

```mermaid
flowchart LR
    UI["画面<br/>（イベントハンドラー）"] --> UC[ユースケース] --> D[ドメイン]
    UC --> DB[(DB)]
    D -. 例外 .-> UI
    DB -. 例外 .-> UC
```

- ドメインやユースケースの途中で `catch (Exception)` して握りつぶさない
- 捕まえるのは、**対処方法が決まっている場所**：画面のイベントハンドラー（利用者に知らせる）、ユースケースの入口（トランザクションを戻す）、アプリ全体のハンドラー（ログに残して落とす）
- 条件付きで捕まえたいときは例外フィルター `catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.TooManyRequests)` を使うと、条件に合わない例外はスタックを巻き戻さずに上へ進む

WPF では `Application.DispatcherUnhandledException`、非同期では `TaskScheduler.UnobservedTaskException` が「最後の受け皿」です。段階2で実際に設定します。

### 7-4. 例外のメッセージは開発者向け

例外の `Message` はログに残り、開発者が読むものです。利用者に見せる文言とは分けて考えます。会議室予約では、利用者向けの文言は違反の record（`ReservationRuleViolation.Message`）に持たせ、例外はそれを束ねて運ぶだけにしています。多言語化するときも、直すのは違反の側だけで済みます。

## 8. 会議室予約ではどうしているか

Step 04 の時点の使い分けです。

| 失敗 | 種類 | 表し方 |
|---|---|---|
| null・範囲外の引数、定員0の部屋 | ① | `ArgumentException` 系 |
| 件名が空、2時間超、営業時間外 | ② | `Validate` が違反の一覧を返す |
| 確定済みの変更、期限切れのキャンセル | ② | `CheckReschedule` / `CheckCancel` が違反の一覧を返す |
| 上の②をすり抜けて実行した | ①に近い | `Create` / `Cancel` などが `ReservationRuleException` |

つまり今は「**事前チェック（一覧）＋実行（例外）**」の2段構えです。これは分かりやすい反面、次の弱点があります。

- 呼び出し側が `Check` を飛ばしても、コンパイラは止めてくれない
- チェックが2回走る
- 操作ごとにメソッドが2つずつ増える（`CheckConfirm` と `Confirm`、`CheckCancel` と `Cancel` …）

Step 07 では、これを Result 型（たとえば `Result Cancel(...)` のように、1つのメソッドで「実行して、できなければ理由を返す」形）に寄せるかを、実際のコードで比べます。そのときも、① の `ArgumentException` 系は例外のまま残します。

---

## 考えてみよう（任意）

手元のコードで `catch (Exception)` を1つ探してください。その catch は、上の3種類のどれを捕まえるつもりで書かれていますか？ ①のバグまで一緒に握りつぶしていないか、確かめてみましょう。

## まとめ（3行）

- 失敗を「プログラムの誤り」「想定内の業務上の失敗」「環境の失敗」に分け、誰が直すかで表し方を選ぶ。
- 例外は①③に、戻り値（違反の一覧・Result 型）は②に向く。Result 型を入れても例外はなくならない。
- 投げ直しは `throw;`、独自例外は捕まえて分岐したい人がいるときだけ、捕まえる場所は境界に寄せる。
