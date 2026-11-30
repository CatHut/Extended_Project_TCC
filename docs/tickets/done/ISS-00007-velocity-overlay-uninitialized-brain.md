---
id: ISS-00007
title: Awake の前の Brain を選択すると、Overlay「TCC Velocities」で警告が出続ける
status: 完了
priority: LOW
created: 2026-11-30
closed: 2026-11-30
related:
  - ISS-00006
  - Packages/com.utj.charactercontroller/Editor/Overlays/VelocityOverlay.cs
  - Packages/com.utj.charactercontroller/Runtime/Components/Core/BrainBase.cs
---

## 概要

Play Mode 中に Brain を付けたキャラクターを選択すると、シーンビューの Overlay「TCC Velocities」（`VelocityOverlay`）が `UnassignedReferenceException`（`The variable CachedTransform of CharacterBrain2D has not been assigned.`）を警告として出し続けることがある。ISS-00006 と同じく、`Awake` が呼ばれていない Brain を読むことが原因である。

## 方針

### 再現手順

1. Brain を付けたキャラクターを Prefab にする
2. その Prefab を Prefab Mode で開き、キャラクターを選択したまま Play Mode に入る

### 期待動作

警告を出さない。

### 実際の動作

Overlay の更新のたびに、`VelocityOverlay.UpdateUi` から `BrainBase.LocalVelocity` の例外が `Debug.LogWarning` で出る。

### 原因

Brain を選択すると、`TccEditorTool` が `VelocityOverlay` を作る。`VelocityOverlay.UpdateUi` は `EditorApplication.isPlaying` と Brain が null でないことしか確かめずに、Brain の値を読む。`BrainBase.LocalVelocity` が使う `CachedTransform` は `Awake`（`Initialize`）で設定されるので、`Awake` の前は null である。Prefab Mode のオブジェクトは、Play Mode 中でもスクリプトが動かないため `Awake` が呼ばれない。例外は `try/catch` で受けて警告にしているので、エラーではなく警告になる。元の Project_TCC から変わっていない箇所である。

ほかの Overlay（`ControlPriorityOverlay`・`EffectOverlay`）は、コンポーネントの値（`Priority`・`Velocity`）を読むだけで、`Awake` の前でも例外を出さない。

### 修正

- `VelocityOverlay.UpdateUi`: Brain がプレビューのシーン（Prefab Mode など。`EditorSceneManager.IsPreviewScene`）にあるとき、または非アクティブのときは値を読まない（表示は更新されない）
  - 非アクティブのまま一度も有効になっていない Brain も `Awake` の前なので、あわせて除く。一度有効になってから非アクティブにした Brain は、最後の値の表示が残る
- 実行時のコード（`BrainBase`）は変えない
- バージョンを 0.8.2 にする（エディタ拡張の修正のみ。互換性は変わらない）

エディタの Overlay の表示に関わる修正なので、自動テストは追加しない。

## 完了条件

- [x] コンパイルが通る
- [x] PlayMode テストがすべて成功する（Editor で 235 件）
- [x] ユーザが再現手順で警告が出ないことを確認する
- [x] ユーザが通常のシーンの Brain を選択したとき、Overlay の値が今までどおり更新されることを確認する

## 作業ログ

- 2026-11-30: 作成・修正。ユーザから報告を受けた。原因をコードで確認し、修正した
- 2026-11-30: PlayMode テスト 235 件がすべて成功。ユーザの確認待ち
- 2026-11-30: ユーザが再現手順で警告が出ないこと、通常のシーンの Brain で Overlay が表示・更新されることを確認。完了
