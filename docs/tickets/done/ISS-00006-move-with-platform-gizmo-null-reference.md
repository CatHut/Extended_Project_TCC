---
id: ISS-00006
title: MoveWithPlatform を Awake の前に選択すると、Gizmo の描画で NullReferenceException が出続ける
status: 完了
priority: MID
created: 2026-11-30
closed: 2026-11-30
related:
  - Packages/com.utj.charactercontroller/Runtime/Components/Effect/MoveWithPlatform.cs
  - Packages/com.utj.charactercontroller/Tests/Scripts/MoveWithPlatformTest.cs
---

## 概要

Play Mode 中に `MoveWithPlatform` を付けたキャラクターを選択すると、`MoveWithPlatform.OnDrawGizmosSelected` で `NullReferenceException` が出て、選択している間ずっと出続けることがある。

## 方針

### 再現手順

1. `MoveWithPlatform` を付けたキャラクターを Prefab にする
2. その Prefab を Prefab Mode で開き、キャラクターを選択したまま Play Mode に入る

非アクティブのまま一度も有効になっていないキャラクターを、Play Mode 中に選択しても同じになる。

### 期待動作

例外を出さない。

### 実際の動作

シーンビューを描き直すたびに、`OnDrawGizmosSelected` の `_platform.IsActive` で `NullReferenceException` が出る。

### 原因

`_platform` は `Awake` で作られる。`OnDrawGizmosSelected` は `Application.isPlaying` しか確かめていないので、Play Mode 中でも `Awake` が呼ばれていないオブジェクト（Prefab Mode のオブジェクト、非アクティブのまま一度も有効になっていないオブジェクト）を選択すると、null の `_platform` を読む。元の Project_TCC から変わっていない箇所である。

また、`DrawPlatformGizmos` は `GetComponent<CharacterSettings>()` の結果を確かめずに使っている。

### 修正

- `OnDrawGizmosSelected`: `_platform` が null のとき（`Awake` の前）は何も描かない
- `DrawPlatformGizmos`: `CharacterSettings` がないときは高さを 0 として描く
- バージョンを 0.8.1 にする（挙動の修正のみ。互換性は変わらない）

## 完了条件

- [x] `Awake` の前に `OnDrawGizmosSelected` を呼んでも例外を出さないテストを追加する
- [x] PlayMode テストがすべて成功する（Editor で 235 件）
- [x] ユーザが再現手順で例外が出ないことを確認する

## 作業ログ

- 2026-11-30: 作成・修正。ユーザから報告を受けた。原因をコードで確認し、修正とテストを加えた
- 2026-11-30: PlayMode テスト 235 件（追加した 3 件を含む）がすべて成功。ユーザの確認待ち
- 2026-11-30: ユーザが再現手順で例外が出ないことを確認。完了
