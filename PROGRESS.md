# PROGRESS（追加記録）

毎週の追加内容と、ビルド・テストの結果を記録します。次回の作業はこのファイルを読んでから始めます。

## 次回やること

- **次の週番号：第4週（2027-01-02）**
- 次の読み物：004（実務品質）例外設計と Result 型
- 次のステップ：Step 04 状態遷移：仮予約→確定→キャンセル、キャンセル期限（Step 03 の `Reschedule` を状態でどう制限するかも決める。キャンセル期限の判定には「現在時刻」が要るので、Step 07 の TimeProvider までは引数で `DateTimeOffset now` を渡す形を検討）
- 最初に確認すること：直近の GitHub Actions の結果（`gh api repos/Nakahira0225/csharp-skill-lab/actions/runs?per_page=5`）
- CI の注意：第3週の CI で「Node.js 20 is deprecated（actions/checkout@v4, actions/setup-dotnet@v4）」の警告が出た（失敗ではない）。第4週に actions/checkout@v5・actions/setup-dotnet@v5 へ上げ、通ることを確認する（理由を短く PROGRESS に残す）
- タグ：この環境ではタグの push が拒否される（第1〜3週とも）。差分リンクは SHA で `compare/cab01d86249f...<step-04 の SHA>` とする。念のため `git push origin step-01` を1回だけ試す

## 記録

| 週 | 日付 | 読み物 | ステップ | ローカルのビルド・テスト | CI |
|---|---|---|---|---|---|
| 1 | 2026-12-12 | [001 レイヤードからクリーン/オニオン/ヘキサゴナルへ](readings/001-architecture-dependency-direction.md) | [01 ソリューションの骨組みと TimeSlot](project/steps/step01.md)（コミット `08d165eeb42f`） | Domain / Application / ConsoleApp はビルド・実行成功。テストは NuGet に接続できず xUnit を復元できないため、xUnit 互換の簡易ランナーで同じテストコードを実行（14ケース成功）。**dotnet test はローカル未実行** | 成功（windows-latest、14/14 合格）[run](https://github.com/Nakahira0225/csharp-skill-lab/actions/runs/48907850813) |
| 2 | 2026-12-19 | [002 record と値の等価性を使いこなす](readings/002-modern-csharp-record-equality.md) | [02 予約ルール：2時間まで・営業時間内](project/steps/step02.md)（コミット `0510695550f1`） | Domain / ConsoleApp はビルド・実行成功。テストは前週と同じ xUnit 互換の簡易ランナーで実行（34ケース成功）。**dotnet test はローカル未実行**（NuGet 不可） | 成功（windows-latest、34/34 合格）[run](https://github.com/Nakahira0225/csharp-skill-lab/actions/runs/50419951269) |
| 3 | 2026-12-26 | [003 テスト名の付け方と境界値](readings/003-testing-names-and-boundaries.md) | [03 エンティティ：Room と Reservation](project/steps/step03.md)（コミット `cab01d86249f`） | Domain / ConsoleApp はビルド・実行成功。テストは xUnit 互換の簡易ランナーで実行（70ケース成功、うち36ケースが今回追加）。**dotnet test はローカル未実行**（NuGet 不可） | 成功（windows-latest、70/70 合格）[run](https://github.com/Nakahira0225/csharp-skill-lab/actions/runs/51872687208) |

## 作業メモ（次回の自分向け）

- 作業環境：Ubuntu 24.04 のコンテナ。.NET 10 SDK は `apt-get install dotnet-sdk-10.0` で入る（dot.net のインストールスクリプトはネットワーク制限で取得不可）。
- **NuGet（api.nuget.org）はネットワーク制限で接続できない。** パッケージ参照のないプロジェクトはビルドできるが、テストプロジェクト（xUnit）は復元できない。代わりに、スクラッチ領域に xUnit 互換の属性と Assert を持つ簡易ランナーを作り、テストコードをそのままコンパイルして実行した。最終確認は GitHub Actions に任せる。
- 段階2の WPF（`net10.0-windows` + `EnableWindowsTargeting`）は、Linux では参照パック（Microsoft.WindowsDesktop.App.Ref）を NuGet から取る必要があるため、この環境ではローカルビルドできない見込み。CI（windows-latest）で確認する。
- テストのパッケージ版：Microsoft.NET.Test.Sdk 17.14.1 / xunit 2.9.3 / xunit.runner.visualstudio 3.1.4。
- ソリューションは `.slnx` 形式（.NET 10 の `dotnet new sln` の既定）。
- 共通設定は `project/Directory.Build.props`（net10.0、Nullable、TreatWarningsAsErrors）。WPF プロジェクトでは TargetFramework を上書きする。
- 時刻は `DateTimeOffset`。営業時間は `BusinessHours`（Open / Close / TimeZoneInfo）で、現地時刻に変換して判定する（Step 02）。テストでは `TimeZoneInfo.CreateCustomTimeZone` で UTC+9 を自作し、OS のタイムゾーン DB に依存しない。
- ルール違反は `ReservationPolicy.Check` が `IReadOnlyList<ReservationRuleViolation>`（abstract record の派生）で返す。Step 07 で Result 型などに整理し直す予定（Step 02 の解説で予告済み）。
- 簡易テストランナーの作り方：スクラッチに Exe プロジェクトを作り、`tests/MeetingRooms.Domain.Tests/*.cs` を `Compile Include`、Domain を ProjectReference。`Xunit` 名前空間に Fact / Theory / InlineData と使う Assert（Equal, NotEqual, True, False, Throws, Empty, Single, IsType, Collection, Contains（文字列とコレクションの2種））を自作し、リフレクションで実行する。新しい Assert を使ったら追加すること。
- 簡易ランナーでは xunit.analyzers が動かないので、CI で初めて出る警告（＝TreatWarningsAsErrors でエラー）に注意。`[InlineData(null)]` は nullable 警告の恐れがあるので避け、null は別の `[Fact]` にしている。`Assert.True(x == null)` のようなリテラル比較も避ける。
- テストの共通データは `tests/MeetingRooms.Domain.Tests/TestData.cs`（Jst、Policy、At、RoomIdOf、ReservationIdOf）。`using static` で使う。既存の `ReservationPolicyTests` は独自のヘルパーを持ったまま（必要なら後で寄せる）。
- Step 03 の設計メモ：エンティティは `Entity<TId>`（ID 等価、`==` も ID）。ID は `readonly record struct RoomId/ReservationId`（Guid.Empty 拒否、`New()` は Guid v7）。`Reservation` は private コンストラクター＋`Validate`（違反一覧）＋`Create`（違反なら `ReservationRuleException`）。DB からの復元経路は段階3で別に作る（ルールを当て直さない）と解説で予告済み。件名は50文字（string.Length）、部屋名は30文字。
- Issue：第3週の時点では0件。
- **タグの push がこの環境では拒否される**（`git push origin step-01` が HTTP 403、GitHub API での ref 作成も不可）。main への push は通る。ローカルにはタグ `step-01` を作成済みだが、コンテナは毎回作り直されるので次回は残っていない。次回は `git tag step-01 08d165eeb42f` で作り直してから push を再試行する。

## ステップとコミットの対応

| ステップ | コミット | タグ |
|---|---|---|
| 01 | `08d165eeb42f071278a45148787b217ee995cc9c` | 未 push（環境の制限） |
| 02 | `0510695550f188afbd99f3a0d9d86572642e9a2b` | 未 push（環境の制限） |
| 03 | `cab01d86249f612f52850190da4153e765eba2e5` | 未 push（環境の制限） |
