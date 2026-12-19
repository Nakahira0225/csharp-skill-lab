# PROGRESS（追加記録）

毎週の追加内容と、ビルド・テストの結果を記録します。次回の作業はこのファイルを読んでから始めます。

## 次回やること

- **次の週番号：第3週（2026-12-26）**
- 次の読み物：003（テスト設計・TDD）テスト名の付け方と境界値
- 次のステップ：Step 03 エンティティ：Room と Reservation（Step 02 の `ReservationPolicy` を予約作成時にどう使うかも決める）
- 最初に確認すること：直近の GitHub Actions の結果（`gh api repos/Nakahira0225/csharp-skill-lab/actions/runs?per_page=5`）
- タグ：この環境ではタグの push が拒否される（第1・2週とも）。差分リンクは SHA で `compare/0510695550f1...<step-03 の SHA>` とする。念のため `git push origin step-01` を1回だけ試し、通ったら step-01〜03 をまとめて push してリンクをタグに切り替える

## 記録

| 週 | 日付 | 読み物 | ステップ | ローカルのビルド・テスト | CI |
|---|---|---|---|---|---|
| 1 | 2026-12-12 | [001 レイヤードからクリーン/オニオン/ヘキサゴナルへ](readings/001-architecture-dependency-direction.md) | [01 ソリューションの骨組みと TimeSlot](project/steps/step01.md)（コミット `08d165eeb42f`） | Domain / Application / ConsoleApp はビルド・実行成功。テストは NuGet に接続できず xUnit を復元できないため、xUnit 互換の簡易ランナーで同じテストコードを実行（14ケース成功）。**dotnet test はローカル未実行** | 成功（windows-latest、14/14 合格）[run](https://github.com/Nakahira0225/csharp-skill-lab/actions/runs/48907850813) |
| 2 | 2026-12-19 | [002 record と値の等価性を使いこなす](readings/002-modern-csharp-record-equality.md) | [02 予約ルール：2時間まで・営業時間内](project/steps/step02.md)（コミット `0510695550f1`） | Domain / ConsoleApp はビルド・実行成功。テストは前週と同じ xUnit 互換の簡易ランナーで実行（34ケース成功）。**dotnet test はローカル未実行**（NuGet 不可） | 成功（windows-latest、34/34 合格）[run](https://github.com/Nakahira0225/csharp-skill-lab/actions/runs/50419951269) |

## 作業メモ（次回の自分向け）

- 作業環境：Ubuntu 24.04 のコンテナ。.NET 10 SDK は `apt-get install dotnet-sdk-10.0` で入る（dot.net のインストールスクリプトはネットワーク制限で取得不可）。
- **NuGet（api.nuget.org）はネットワーク制限で接続できない。** パッケージ参照のないプロジェクトはビルドできるが、テストプロジェクト（xUnit）は復元できない。代わりに、スクラッチ領域に xUnit 互換の属性と Assert を持つ簡易ランナーを作り、テストコードをそのままコンパイルして実行した。最終確認は GitHub Actions に任せる。
- 段階2の WPF（`net10.0-windows` + `EnableWindowsTargeting`）は、Linux では参照パック（Microsoft.WindowsDesktop.App.Ref）を NuGet から取る必要があるため、この環境ではローカルビルドできない見込み。CI（windows-latest）で確認する。
- テストのパッケージ版：Microsoft.NET.Test.Sdk 17.14.1 / xunit 2.9.3 / xunit.runner.visualstudio 3.1.4。
- ソリューションは `.slnx` 形式（.NET 10 の `dotnet new sln` の既定）。
- 共通設定は `project/Directory.Build.props`（net10.0、Nullable、TreatWarningsAsErrors）。WPF プロジェクトでは TargetFramework を上書きする。
- 時刻は `DateTimeOffset`。営業時間は `BusinessHours`（Open / Close / TimeZoneInfo）で、現地時刻に変換して判定する（Step 02）。テストでは `TimeZoneInfo.CreateCustomTimeZone` で UTC+9 を自作し、OS のタイムゾーン DB に依存しない。
- ルール違反は `ReservationPolicy.Check` が `IReadOnlyList<ReservationRuleViolation>`（abstract record の派生）で返す。Step 07 で Result 型などに整理し直す予定（Step 02 の解説で予告済み）。
- 簡易テストランナーの作り方：スクラッチに Exe プロジェクトを作り、`tests/MeetingRooms.Domain.Tests/*.cs` を `Compile Include`、Domain を ProjectReference。`Xunit` 名前空間に Fact / Theory / InlineData と使う Assert（Equal, NotEqual, True, False, Throws, Empty, Single, IsType, Collection, Contains）を自作し、リフレクションで実行する。新しい Assert を使ったら追加すること。
- Issue：第2週の時点では0件。
- **タグの push がこの環境では拒否される**（`git push origin step-01` が HTTP 403、GitHub API での ref 作成も不可）。main への push は通る。ローカルにはタグ `step-01` を作成済みだが、コンテナは毎回作り直されるので次回は残っていない。次回は `git tag step-01 08d165eeb42f` で作り直してから push を再試行する。

## ステップとコミットの対応

| ステップ | コミット | タグ |
|---|---|---|
| 01 | `08d165eeb42f071278a45148787b217ee995cc9c` | 未 push（環境の制限） |
| 02 | `0510695550f188afbd99f3a0d9d86572642e9a2b` | 未 push（環境の制限） |
