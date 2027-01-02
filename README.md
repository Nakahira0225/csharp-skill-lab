# csharp-skill-lab

C# / WPF の実務経験を土台に、**設計・モダン C#・テスト・実務品質・Web・クラウド** を1年かけて身につけるための学習リポジトリです。
職場の休憩時間などに、スマホの GitHub アプリでも読めるように書いています。

[![build](https://github.com/Nakahira0225/csharp-skill-lab/actions/workflows/build.yml/badge.svg)](https://github.com/Nakahira0225/csharp-skill-lab/actions/workflows/build.yml)

## 進め方

- 毎週土曜に **読み物1本** と **成長型プロジェクト1ステップ** が追加されます。
- どちらも **20〜60分** で終わる分量です。
- 各回の冒頭に「所要時間の目安」と「この回で分かること」、最後に「3行のまとめ」があります。
- 成長型ステップの最後には確認クイズがあります（答えは折りたたみ）。
- 要望（難易度、分量、扱ってほしいテーマなど）は Issue に書いてください。次の追加時に参考にします。

1年の計画は [ROADMAP.md](ROADMAP.md)、毎週の追加記録は [PROGRESS.md](PROGRESS.md) にあります。

## フォルダ構成

```
csharp-skill-lab/
├─ readings/          … 読み物（1週1本、テーマのローテーション）
├─ project/           … 成長型プロジェクト「会議室予約」
│  ├─ MeetingRooms.slnx
│  ├─ src/            … 本体（Domain / Application / 画面）
│  ├─ tests/          … テスト（xUnit）
│  └─ steps/          … 各ステップの解説（stepNN.md）
├─ ROADMAP.md         … 1年プラン
├─ PROGRESS.md        … 週ごとの追加記録
└─ .github/workflows/ … CI（GitHub Actions）
```

読み物と成長型プロジェクトは別々に読めます。関連があるときは、互いにリンクしています。

## 成長型プロジェクト「会議室予約」

社内の会議室を日時指定で予約するアプリを、Console → WPF → DB → Web → クラウドと1年かけて育てます。業務ロジックは1つにして、すべての画面から共有します。

- 各ステップの解説から、そのステップ時点のコードと前のステップとの差分（GitHub の compare）を見られます。各ステップのコミットは [PROGRESS.md](PROGRESS.md) に記録しています。
- 動かし方（.NET 10 SDK が必要）：

```
cd project
dotnet test
dotnet run --project src/MeetingRooms.ConsoleApp
```

## 教材一覧

### 読み物

| # | 分類 | タイトル | 目安 |
|---|---|---|---|
| 001 | アーキテクチャ | [レイヤードからクリーン/オニオン/ヘキサゴナルへ](readings/001-architecture-dependency-direction.md) | 25〜35分 |
| 002 | モダンC# | [record と値の等価性を使いこなす](readings/002-modern-csharp-record-equality.md) | 25〜35分 |
| 003 | テスト設計・TDD | [テスト名の付け方と境界値](readings/003-testing-names-and-boundaries.md) | 25〜35分 |
| 004 | 実務品質 | [例外設計と Result 型](readings/004-quality-exceptions-and-result.md) | 25〜35分 |

### 成長型ステップ

| # | 段階 | タイトル | 目安 |
|---|---|---|---|
| 01 | 1 アーキテクチャの土台 | [ソリューションの骨組みと TimeSlot 値オブジェクト](project/steps/step01.md) | 30〜45分 |
| 02 | 1 アーキテクチャの土台 | [予約ルール：2時間まで・営業時間内](project/steps/step02.md) | 30〜45分 |
| 03 | 1 アーキテクチャの土台 | [エンティティ：Room と Reservation](project/steps/step03.md) | 30〜45分 |
| 04 | 1 アーキテクチャの土台 | [状態遷移：仮予約→確定→キャンセル、キャンセル期限](project/steps/step04.md) | 30〜45分 |

## 技術スタック

- .NET 10（LTS）/ 最新の C#
- テスト：xUnit
- WPF は `net10.0-windows`（段階2から）
- CI：GitHub Actions（windows-latest）
