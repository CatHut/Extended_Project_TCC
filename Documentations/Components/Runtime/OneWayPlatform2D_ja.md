# OneWayPlatform2D

#### **Namespace**: Unity.TinyCharacterController.Modifier
---

## 概要:
`OneWayPlatform2D` は、2D のコライダーを一方通行の足場（すり抜け床）にする目印のコンポーネントです。`CharacterBrain2D`・`GroundCheck2D`・`HeadContactCheck2D` で動くキャラクターは、この足場を横と下からはすり抜け、上面には乗れます。`Collider2D` と同じ GameObject に付けます。

## 機能と操作:
- **乗れるかどうかの判定**: キャラクターの足元（Transform の位置）が、上面 − `_tolerance` より上にあるときだけ、足場として扱う。上面は、コライダーの AABB の上端（`Collider2D.bounds.max.y`）。
- **上へ動く足場への対応**: 上面には、今の上面と、前のフレームの終わり（`LateUpdate`）の上面の低いほうを使う。足場が上へ動いてキャラクターの足元に入り込んでも、すり抜けずに上に押し出される。
- **各部品での扱い**:
  - `CharacterBrain2D`: 下向きの移動で上面に当たったときだけ止める。めり込んだときは、乗れるときだけ真上に押し出す（ほかのコライダーとの重なりを先に解消するので、天井に押し下げられたキャラクターは足場をすり抜けて落ちる）。
  - `GroundCheck2D`: 乗れるときだけ地面にする。
  - `HeadContactCheck2D`: 無視する。
- **動く足場**: 足場に `MovePlatform`、キャラクターに `MoveWithPlatform` を付けると、乗ったキャラクターが足場と一緒に動く。足場を動かすスクリプトは、`MoveWithPlatform` が床の動きを読むより前（`DefaultExecutionOrder` が -101 より小さい値。`MovePlatform` は -200）に動かす。後で動かすと、追従が 1 フレーム遅れる。

## 注意:
- 回転した足場・斜面には対応しない（上面は AABB の上端で決まる）。
- Unity の `PlatformEffector2D` は、物理シミュレーションの接触に効くもので、2D のキャラクターの部品（`Physics2D` の判定を使う）には効かない。
- 3D 用の部品（`CharacterBrain`・`GroundCheck` など）では使えない。

## プロパティ
| Name | Description |
|------------------|------|
| `_tolerance` | 足元が上面からどれだけ下にあっても乗れるか。既定 0.05。 |
| `Tolerance` | `_tolerance` を取得・設定する。 |
| `Top` | 上面の高さ（コライダーの AABB の上端）。 |

## メソッド
| Name | Function |
|------------------|------|
| ``public bool`` CanStandOn(float feetY) | 足元の高さが `feetY` のキャラクターが、この足場に乗れる（すり抜けない）かどうかを返す。 |
