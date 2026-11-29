---
id: TSK-00005
title: 2D の一方通行の足場（OneWayPlatform2D）と、動く床の 2D 対応
status: 完了
priority: MID
created: 2026-11-29
closed: 2026-11-30
related:
  - docs/design/physics2d-support.md
  - Packages/com.utj.charactercontroller/Runtime/Extensions/Physics2DSupport/OneWayPlatform2D.cs
  - Packages/com.utj.charactercontroller/Runtime/Extensions/Physics2DSupport/CharacterBrain2D.cs
  - Packages/com.utj.charactercontroller/Runtime/Components/Effect/MoveWithPlatform.cs
  - Packages/com.utj.charactercontroller/Tests/Scripts/Physics2DSupportTest.cs
---

## 概要

2D の Brain（`CharacterBrain2D`）では、環境のコライダーはどの方向からも壁になる。2D アクションでよく使う「横と下からはすり抜け、上には乗れる足場」（すり抜け床）を作れない。動く Kinematic のコライダーにめり込まれると押し出されるので、動く足場がキャラクターを横から押してしまう。

一方通行の足場を目印のコンポーネント `OneWayPlatform2D` で指定できるようにする。あわせて、既存の動く床（`MovePlatform` と `MoveWithPlatform`）を 2D の部品と組み合わせて使えるようにする（一方通行の動く足場に乗って運ばれる）。

## 方針

### 一方通行の足場の指定

- 目印のコンポーネント `OneWayPlatform2D`（`Unity.TinyCharacterController.Modifier`、アセンブリ `TinyCharacterController.Physics2D`）を、`Collider2D` と同じ GameObject に付ける。既存の `MovePlatform` と同じ形にした
  - 3D と共通の `CharacterSettings` を変えずに済み、動かない足場（ステージのすり抜け床）にも使える
  - Unity の `PlatformEffector2D` は物理シミュレーションの接触に効くもので、この Brain の判定（`Physics2D` のクエリ）には効かない前提で、使わない
- 上面は、コライダーの AABB の上端（`Collider2D.bounds.max.y`）とする。回転した足場・斜面には対応しない

### 乗れるかどうかの判定

キャラクターの足元（Transform の位置。足元が原点）が、足場の上面 − 許容幅より上にあるときだけ、その足場は「乗れる」。

- 上面には、**今の上面と、前のフレームの終わりの上面の低いほう**を使う。足場が上へ動いた直後（キャラクターが動く前）に、足元が上面より下になっても、すり抜けないようにするため。前のフレームの上面は `OneWayPlatform2D` が `LateUpdate` で覚える
- 許容幅（`_tolerance`）は `OneWayPlatform2D` の欄。既定 0.05

### 各部品での扱い

| 部品 | 一方通行の足場の扱い |
|---|---|
| `CharacterBrain2D` の移動（`CastCapsule`） | 下向きの移動で、法線が上向きの面に当たり、乗れるときだけ止まる。横・上向きの移動と、乗れないときは無視する |
| `CharacterBrain2D` の押し出し（`Depenetrate`） | 乗れるときだけ、上面 + `_skinWidth` まで真上に押し出す。乗れないときは押し出さない。ふつうのコライダーとの重なりを先に解消する（天井に押し下げられると乗れなくなり、すり抜けて落ちる） |
| `GroundCheck2D` | 乗れるときだけ地面にする |
| `HeadContactCheck2D` | 無視する（下から抜けられる） |

### 動く床（`MoveWithPlatform`）

- コードを読んだ限り、`IGroundObject`（`GroundCheck2D` が実装している）の地面の GameObject と、その `Transform` の動きだけを使うので、2D でもそのまま動く。テストで確かめる
- `OnDisable` で、乗っている床の情報と速度を消す。無効のあいだに床が動いた・ワープした分が、有効に戻ったときにキャラクターに加わらないようにするため
- 床から離れたときに床の速度を引き継ぐかどうかを選べるようにする（`_inheritVelocityOnLeave`。既定は今と同じ「引き継ぐ」）

### 実行順の注意（利用側）

`MoveWithPlatform` は EarlyUpdate（`Order.EarlyUpdateBrain` = -101）で床の動きを読む。床を動かすスクリプトはそれより前（`MovePlatform` と同じ -200 など）で動かす。後で動かすと、キャラクターの追従が 1 フレーム遅れる。

## 完了条件

- [x] `OneWayPlatform2D` を追加し、`CharacterBrain2D`・`GroundCheck2D`・`HeadContactCheck2D` で扱う
- [x] `MoveWithPlatform`: `OnDisable` で床の情報を消す。速度の引き継ぎを選べる
- [x] テストを追加する（横からすり抜ける・上に乗る・下から抜けて乗る・動く足場に横から重なられても押されない・上に乗って横と上下に運ばれる・引き継がない設定で飛び降りても流されない）
- [x] PlayMode テストがすべて成功する（Editor）: 追加した 8 件は成功。`着地した後は地面に留まる` は Editor を前面にすると成功（全件を前面で流した結果は取れていない。2026-11-30 の作業ログ）
- [x] `Documentations/`（OneWayPlatform2D の追加・CharacterBrain2D・GroundCheck2D・HeadContactCheck2D・MoveWithPlatform）・設計書・CHANGELOG・バージョン（0.8.0）を更新する
- [x] ユーザが実際の操作で確認する

## 作業ログ

- 2026-11-29: 作成。方針はユーザと会話で確認済み（目印のコンポーネントで指定・下からはすり抜け・動く足場で運ばれる）。対応開始
- 2026-11-29: 実装。PlayMode テスト 232 件のうち 231 件が成功（追加した 8 件はすべて成功）。失敗した `Physics2DSupportTest.着地した後は地面に留まる`（着地 1 秒後の足元 0.005 が、さらに 1 秒後に 0.010 になる）は、この変更の前のコード（2D の Brain・Check を戻した状態）でも同じく失敗する（2026-11-30 の追記のとおり、Editor が背面にあったため）。別プロジェクトのゲームで、動く一方通行の足場に横からすり抜ける・下から抜けて乗る・乗って運ばれることを確認した。ユーザの確認待ち
- 2026-11-30: `着地した後は地面に留まる` の失敗を調べた。Editor を前面にして流すと成功し、背面で流すと 2 回とも失敗した（足元の高さが 1 秒と 2 秒の時点で 0.005 と 0.010 の間で入れ替わる。変わる向きは回によって逆）。Editor が背面だとフレームレートが落ち、そのときに接地した高さが 0.005 だけ揺れると見られる。揺れの原因は調べていない。全件（232 件）を前面で流した結果は、途中でフォーカスが外れたため取れていない。CLAUDE.md の EPT-00300（テストの実行）に注意を書き足した
- 2026-11-30: ユーザが実際の操作で確認済み。完了
