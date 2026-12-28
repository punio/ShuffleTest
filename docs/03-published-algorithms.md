# 03 公開されているアルゴリズムの調査

調査日：2026-12-26。**元のページは作業環境の通信制限で開けず、検索結果に表示された要約と抜粋をもとにまとめた。** ブログに載せるときは、リンク先で確認すること。

## 01 の「定番アルゴリズム」の出典

- Fisher と Yates が 1938 年の書籍で、紙と鉛筆で行う方法として発表した。配列を使うコンピューター向けの形は Durstenfeld が 1964 年に発表し、Knuth の本で広まった（[Wikipedia](https://en.wikipedia.org/wiki/Fisher%E2%80%93Yates_shuffle)）

## 見つかったアルゴリズム

| 名前 | 年 | 考え方 | 続きから再開するのに必要なもの | 出典 |
|---|---|---|---|---|
| Balanced Shuffle（Martin Fiedler） | 2007 | アーティストなどのグループごとに混ぜ、ダミー曲を入れて長さをそろえ、列ごとに合わせる。ジャンル → アーティストのように入れ子にもできる | 残りの曲 | [KeyJ's Blog](https://keyj.emphy.de/balanced-shuffle/) |
| Spotify の旧方式（Lukáš Poláček） | 2014 | 画像のディザリングから着想。アーティストごとの曲を、少しばらつかせながらほぼ等間隔に置く | 残りの曲 | Spotify Engineering「How to shuffle songs?」（公開終了。下の追記を参照） |
| Spotify の Fewer Repeats | 2025 | ランダムな並びを複数作り、再生履歴と照らして最も新鮮なものを選ぶ。最近聴いた曲が前の方にあるほど減点 | 残りの曲と再生履歴 | [Spotify Engineering](https://engineering.atspotify.com/2025/11/shuffle-making-random-feel-more-human) |
| Cluster Diffusing Shuffles（Kevin Su） | 2020 | 「一様に散らばっているのに規則的には見えない」配置（超一様性）を使う。O(n) の近似版もある | 残りの曲 | [arXiv:2006.09874](https://arxiv.org/abs/2006.09874) |
| フィボナッチハッシュ法 | 2023 | 黄金比を使った計算で、アーティストの曲を散らす | 残りの曲 | [pncnmnp の記事](https://pncnmnp.github.io/blogs/fibonacci-hashing.html) |
| Miller Shuffle | 不明（2023 年に紹介記事） | 並びの配列を持たず、「何番目か」と「シャッフル番号」から曲を計算する | 番号 2 つだけ | [GitHub](https://github.com/RondeSC/Miller_Shuffle_Algo)、[Hackaday](https://hackaday.com/2023/02/19/a-better-playlist-shuffle-algorithm-is-possible) |
| 重み付きランダム順列（Efraimidis–Spirakis） | - | 最後に聴いてからの時間などを重みにして、並べ替え全体を一度に決める | 残りの曲と最後に聴いた時刻 | [VibeRadio の PR](https://github.com/drj-chantschool/VibeRadio/pull/25) |
| Ruffle | 2021 | どの属性を混ぜ、どの属性を続けるかを利用者が選べる | - | [論文 PDF](https://avanzini.di.unimi.it/downloads/publications/presti_smc21.pdf) |

> 追記（2026-12-28）：Spotify の 2014 年の記事は、元の URL（`https://engineering.atspotify.com/2014/02/how-to-shuffle-songs`）では 404 になり、読めなくなっていた。[Internet Archive](https://web.archive.org/web/2024/https://engineering.atspotify.com/2014/02/how-to-shuffle-songs) に残っている可能性がある（作業環境からは未確認）。2025 年の記事は本文を読み、上の説明と合っていることを確認した。

「続きから再開するのに必要なもの」は、GitHub の説明に書かれている Miller Shuffle を除き、仕組みからの推測。
Miller Shuffle の「Fisher–Yates と同程度のランダムさ」は作者の主張で、第三者による検証は見つからなかった。

## このリポジトリの方式との関係

- 「アーティスト分散」は、Spotify の旧方式に近い。
- 「待つほど優先」と同じく、最後に聴いてからの時間で重みを付ける例はすでにある（VibeRadio など）。1 曲ごとに選び直す点が異なる。
- foobar2000、VLC、cmus、MPD などの実装は、今回の検索では確認できなかった。

## 試す候補

1. **Fewer Repeats 風**：Fisher–Yates の弱点だった「並べ替え直しの境目」を、履歴で補う方式。候補の数や減点の式は公開情報から確認できていないので、自分で決めることになる。
2. **Miller Shuffle**：曲数に関係なく、保存データが番号 2 つで済む。
3. **Balanced Shuffle**：「アーティスト分散」との比較用。
