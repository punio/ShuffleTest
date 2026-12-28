# 第三者のコード

次のコードは、このリポジトリの MIT License の対象外で、元のライセンスに従います。

## Miller Shuffle Algorithm

- 対象：`src/ShuffleTest/Published/MillerShuffle.cs`（`MillerShuffleAlgo_e` を C から C# に移植したもの）
- 元のコード：<https://github.com/RondeSC/Miller_Shuffle_Algo>（`MillerShuffle.c`、コミット `8702c97`）
- 著作権：Copyright 2022 Ronald Ross Miller
- 変更点：C# への移植。静的変数によるキャッシュと、未使用の `KEYCODE` を省いた
- ライセンス：リポジトリの LICENSE ファイルは Apache License 2.0（[控え](licenses/Miller_Shuffle_Algo-LICENSE.txt)）

**注意：** 元の `MillerShuffle.c` の冒頭には「license: Attribution-NonCommercial-ShareAlike」という記載と、Apache License 2.0 の URL が並んでいて、LICENSE ファイルと食い違っている。商用で使う場合は、作者に確認すること。
