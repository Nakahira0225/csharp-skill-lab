# PROGRESS（追加記録）

毎週の追加内容と、ビルド・テストの結果を記録します。次回の作業はこのファイルを読んでから始めます。

## 次回やること

- **次の週番号：第2週（2026-12-19）**
- 次の読み物：002（モダンC#）record と値の等価性を使いこなす
- 次のステップ：Step 02 予約ルール：2時間まで・営業時間内
- 最初に確認すること：直近の GitHub Actions の結果（`gh api repos/Nakahira0225/csharp-skill-lab/actions/runs?per_page=5`）
- タグ：まず `git push origin step-01` を再試行する。通れば step-02 もタグで push し、差分リンクは `compare/step-01...step-02`。通らなければ SHA で `compare/08d165eeb42f...<step-02 の SHA>` とする

## 記録

| 週 | 日付 | 読み物 | ステップ | ローカルのビルド・テスト | CI |
|---|---|---|---|---|---|
| 1 | 2026-12-12 | [001 レイヤードからクリーン/オニオン/ヘキサゴナルへ](readings/001-architecture-dependency-direction.md) | [01 ソリューションの骨組みと TimeSlot](project/steps/step01.md)（コミット `08d165eeb42f`） | Domain / Application / ConsoleApp はビルド・実行成功。テストは NuGet に接続できず xUnit を復元できないため、xUnit 互換の簡易ランナーで同じテストコードを実行（14ケース成功）。**dotnet test はローカル未実行** | 成功（windows-latest、14/14 合格）[run](https://github.com/Nakahira0225/csharp-skill-lab/actions/runs/48907850813) |

## 作業メモ（次回の自分向け）

- 作業環境：Ubuntu 24.04 のコンテナ。.NET 10 SDK は `apt-get install dotnet-sdk-10.0` で入る（dot.net のインストールスクリプトはネットワーク制限で取得不可）。
- **NuGet（api.nuget.org）はネットワーク制限で接続できない。** パッケージ参照のないプロジェクトはビルドできるが、テストプロジェクト（xUnit）は復元できない。代わりに、スクラッチ領域に xUnit 互換の属性と Assert を持つ簡易ランナーを作り、テストコードをそのままコンパイルして実行した。最終確認は GitHub Actions に任せる。
- 段階2の WPF（`net10.0-windows` + `EnableWindowsTargeting`）は、Linux では参照パック（Microsoft.WindowsDesktop.App.Ref）を NuGet から取る必要があるため、この環境ではローカルビルドできない見込み。CI（windows-latest）で確認する。
- テストのパッケージ版：Microsoft.NET.Test.Sdk 17.14.1 / xunit 2.9.3 / xunit.runner.visualstudio 3.1.4。
- ソリューションは `.slnx` 形式（.NET 10 の `dotnet new sln` の既定）。
- 共通設定は `project/Directory.Build.props`（net10.0、Nullable、TreatWarningsAsErrors）。WPF プロジェクトでは TargetFramework を上書きする。
- 時刻は `DateTimeOffset`。営業時間の判定（Step 02）では、どのタイムゾーンの壁時計で判定するかを決める必要がある（Step 01 の解説で予告済み）。
- Issue：第1週の時点では0件。
- **タグの push がこの環境では拒否される**（`git push origin step-01` が HTTP 403、GitHub API での ref 作成も不可）。main への push は通る。ローカルにはタグ `step-01` を作成済みだが、コンテナは毎回作り直されるので次回は残っていない。次回は `git tag step-01 08d165eeb42f` で作り直してから push を再試行する。

## ステップとコミットの対応

| ステップ | コミット | タグ |
|---|---|---|
| 01 | `08d165eeb42f071278a45148787b217ee995cc9c` | 未 push（環境の制限） |
