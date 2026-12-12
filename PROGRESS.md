# PROGRESS（追加記録）

毎週の追加内容と、ビルド・テストの結果を記録します。次回の作業はこのファイルを読んでから始めます。

## 次回やること

- **次の週番号：第2週（2026-12-19）**
- 次の読み物：002（モダンC#）record と値の等価性を使いこなす
- 次のステップ：Step 02 予約ルール：2時間まで・営業時間内（タグ `step-02`、差分リンクは `compare/step-01...step-02`）
- 最初に確認すること：第1週の push 後の GitHub Actions の結果（下の「CI 確認待ち」）

## 記録

| 週 | 日付 | 読み物 | ステップ | ローカルのビルド・テスト | CI |
|---|---|---|---|---|---|
| 1 | 2026-12-12 | [001 レイヤードからクリーン/オニオン/ヘキサゴナルへ](readings/001-architecture-dependency-direction.md) | [01 ソリューションの骨組みと TimeSlot](project/steps/step01.md)（`step-01`） | Domain / Application / ConsoleApp はビルド・実行成功。テストは NuGet に接続できず xUnit を復元できないため、xUnit 互換の簡易ランナーで同じテストコードを実行（14ケース成功）。**dotnet test はローカル未実行** | 確認待ち |

## 作業メモ（次回の自分向け）

- 作業環境：Ubuntu 24.04 のコンテナ。.NET 10 SDK は `apt-get install dotnet-sdk-10.0` で入る（dot.net のインストールスクリプトはネットワーク制限で取得不可）。
- **NuGet（api.nuget.org）はネットワーク制限で接続できない。** パッケージ参照のないプロジェクトはビルドできるが、テストプロジェクト（xUnit）は復元できない。代わりに、スクラッチ領域に xUnit 互換の属性と Assert を持つ簡易ランナーを作り、テストコードをそのままコンパイルして実行した。最終確認は GitHub Actions に任せる。
- 段階2の WPF（`net10.0-windows` + `EnableWindowsTargeting`）は、Linux では参照パック（Microsoft.WindowsDesktop.App.Ref）を NuGet から取る必要があるため、この環境ではローカルビルドできない見込み。CI（windows-latest）で確認する。
- テストのパッケージ版：Microsoft.NET.Test.Sdk 17.14.1 / xunit 2.9.3 / xunit.runner.visualstudio 3.1.4。
- ソリューションは `.slnx` 形式（.NET 10 の `dotnet new sln` の既定）。
- 共通設定は `project/Directory.Build.props`（net10.0、Nullable、TreatWarningsAsErrors）。WPF プロジェクトでは TargetFramework を上書きする。
- 時刻は `DateTimeOffset`。営業時間の判定（Step 02）では、どのタイムゾーンの壁時計で判定するかを決める必要がある（Step 01 の解説で予告済み）。
- Issue：第1週の時点では0件。
