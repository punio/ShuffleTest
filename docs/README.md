# 調査の記録

ブログなどにまとめるための記録です。実験を追加するときは、新しい番号のファイルを足し、以前の記録は書き換えません。

| 記録 | 内容 | 実行方法 | 出力の控え |
|---|---|---|---|
| [01 基本の実験](01-basic.md) | 定番アルゴリズムの調査、採点方法、4 方式の比較、中断・再開、曲の増減 | `dotnet run -c Release --project src/ShuffleTest` | [results/basic.txt](results/basic.txt) |
| [02 アーティスト実験](02-artist.md) | 同じアーティストの連続を避ける | `dotnet run -c Release --project src/ShuffleTest -- artist` | [results/artist.txt](results/artist.txt) |
| [03 公開アルゴリズムの調査](03-published-algorithms.md) | ネット上で公開されている方式と出典 | - | - |
| [04 公開アルゴリズムの実験](04-published-experiment.md) | Fewer Repeats 風と Miller Shuffle を、基本の実験と同じ条件で比べる | `dotnet run -c Release --project src/ShuffleTest -- published` | [results/published.txt](results/published.txt) |
| [05 GUID での保存サイズ](05-save-size.md) | 曲を GUID で保存する場合のサイズを、全方式で比べる | `dotnet run -c Release --project src/ShuffleTest -- size` | [results/size.txt](results/size.txt) |
| [06 GUID での保存・再開（全方式）](06-guid-resume.md) | 中断中の曲の増減への対応を、残りの 4 方式にも広げる | `dotnet run -c Release --project src/ShuffleTest -- library` | [results/library.txt](results/library.txt) |
| [07 再起動とシード](07-reboot-seed.md) | 再起動のたびに乱数のシードが同じになる環境での影響と対策 | `dotnet run -c Release --project src/ShuffleTest -- seed` | [results/seed.txt](results/seed.txt) |
| [08 最終測定](08-final.md) | 全 8 方式を同じ条件でまとめて測る。追加した曲が早めに流れるかも採点する | `dotnet run -c Release --project src/ShuffleTest -- final` | [results/final.txt](results/final.txt) |

- 乱数のシードは固定なので、得点は再実行しても同じになります。処理時間は環境によって変わります。
- 控えの処理時間は、クラウド上の Linux コンテナー（.NET 11.0.1）で測ったものです。
- 保存サイズは、01（増減対応版を除く）・02・04 では曲を「位置」（1～4 バイト）で表した値。GUID で保存する場合は 05 を見ること。
- パラメーターの値と決めた理由は [PARAMETERS.md](../PARAMETERS.md) にあります。
