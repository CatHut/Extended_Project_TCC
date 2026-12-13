# Changelog

この CHANGELOG は、このフォーク（Extended_Project_TCC）で加えた変更だけを記録する。0.7.0 までの変更内容は記録していない。

## [0.8.4] - 2026-12-13

### Fixed

- `AnimatorMoveControl`: Compensate Blocked Descent でためた下降の量が、`AnimatorMoveBehaviour` を持つ別のステートへ続けて移っても消えずに残り、次のクリップの上向きの動きを打ち消していた（例: 着地のクリップの屈みでためた量で、続けて出した跳び上がるクリップが低くなる）。ためた量は 1 つのクリップの中の屈みと戻りのためのものなので、Animator が別のステートへ移り始めたとき（遷移の開始時。遷移がなければ現在のステートが変わったとき）に消すようにした

## [0.8.3] - 2026-12-13

### Fixed

- `AnimatorMoveControl`: `AnimatorMoveBehaviour` の `IsFixedPosition` が有効な間、接地しているキャラクターが `CharacterController` の skinWidth の分だけ地面より下に沈んでいた。Warp は `CharacterController.Move` だけで動かし、Brain がふだん行う地面に合わせる処理を通らないため。接地しているときは、移動先を GroundCheck の地面の高さより下にしないようにした（Clamp To Ground。初期値 有効）。止めた下降は Compensate Blocked Descent の対象にも数える

## [0.8.2] - 2026-11-30

### Fixed

- シーンビューの Overlay「TCC Velocities」（`VelocityOverlay`）: Play Mode 中に、`Awake` がまだ呼ばれていない Brain（Prefab Mode で開いているもの、非アクティブのまま一度も有効になっていないものなど）を選択すると、`UnassignedReferenceException` の警告が出続けていた。Prefab Mode などのプレビューのシーンにある Brain と、非アクティブの Brain は値を読まないようにした（表示は更新されない）

## [0.8.1] - 2026-11-30

### Fixed

- `MoveWithPlatform`: Play Mode 中に、`Awake` がまだ呼ばれていないキャラクター（非アクティブのもの、Prefab Mode で開いているものなど）を選択すると、Gizmo の描画（`OnDrawGizmosSelected`）で `NullReferenceException` が出続けていた。`Awake` の前は Gizmo を描かないようにした。また、Gizmo の描画で `CharacterSettings` がなくても例外を出さないようにした

## [0.8.0] - 2026-11-29

### Added

- `OneWayPlatform2D`（`Unity.TinyCharacterController.Modifier`、アセンブリ `TinyCharacterController.Physics2D`）: 2D のコライダーを一方通行の足場（すり抜け床）にする目印のコンポーネント。`CharacterBrain2D`・`GroundCheck2D`・`HeadContactCheck2D` で動くキャラクターは、横と下からはすり抜け、上面に乗れる。足元が上面 − `Tolerance` より上にあるときだけ足場として扱う。上へ動く足場に乗っているときにすり抜けないように、前のフレームの上面も使う
- `MoveWithPlatform`: 床から離れたときに床の速度を引き継ぐかどうかを選ぶ `InheritVelocityOnLeave` を追加した（既定は true で、これまでと同じ）
- `Documentations/` に `OneWayPlatform2D` の文書を追加した

### Changed

- `CharacterBrain2D`・`GroundCheck2D`・`HeadContactCheck2D`: `OneWayPlatform2D` を付けたコライダーを一方通行の足場として扱う。付けていないコライダーの扱いは変えていない
- `MoveWithPlatform`: 無効にしたときに、乗っている床と速度を消すようにした。無効の間に床が動いたりワープしたりした分が、有効に戻したときにキャラクターに加わっていた
- `MoveWithPlatform` は `GroundCheck2D` と組み合わせても使える（テストを追加した）。床に `MovePlatform` を付け、床を動かすスクリプトは `DefaultExecutionOrder` を -101 より小さくする

## [0.7.4] - 2026-11-29

### Added

- `MoveControl`: ブレーキ強度と加速度を、実行中にコードから読み書きできるプロパティ `BrakePower`・`Accelerator` を追加した（これまでは Inspector でしか設定できなかった）。挙動は変えていない

## [0.7.3] - 2026-11-24

### Fixed

- `CharacterBrain2D`: 壁などのコライダーにわずか（約 0.01 以上）でもめり込むと、そのコライダーを通り抜けていた。移動の前に、重なっている環境のコライダーから押し出すようにした。動く Kinematic のコライダーにめり込まれたときも押し出される
- `CharacterBrain2D`: 地面に立っているときに、足元が地面の上面よりわずかに下になっていた。押し出しにより、すき間（`_skinWidth`）の分だけ上になる

## [0.7.2] - 2026-11-23

### Added

- 2D 物理（`Collider2D`）で作ったステージで動くキャラクターの部品を、アセンブリ `TinyCharacterController.Physics2D`（`Runtime/Extensions/Physics2DSupport/`）に追加した。物理シミュレーションは使わない
  - `CharacterBrain2D`（`Unity.TinyCharacterController.Brain`）: Kinematic の `Rigidbody2D` と `CapsuleCollider2D` を使い、`Physics2D` の判定で、コライダーの手前で止まり面に沿って滑る移動を行う Brain。XY 平面を動き、Z 座標は変えない。向きは既定で左右の 2 方向にすぐ切り替える（`TurnMode.SnapLeftRight`）
  - `GroundCheck2D`（`Unity.TinyCharacterController.Check`）: `GroundCheck` と同じ地面の判定を 2D で行う。`IGroundObject.GroundCollider` は常に `null` で、2D のコライダーは `GroundCollider2D` で返す
  - `HeadContactCheck2D`（`Unity.TinyCharacterController.Check`）: `HeadContactCheck` と同じ頭上の判定を 2D で行う。`JumpControl` を使う場合に必要
- `Documentations/` に上の3つのコンポーネントの文書を追加した

### 使う側のプロジェクトでの注意

- `TinyCharacterController.Physics2D` アセンブリは、2D 物理のモジュール（`com.unity.modules.physics2d`）が有効なときだけコンパイルされる。`SUPPORT_TCC` は不要
- 2D のキャラクターには 2D 版の Brain と Check を付ける。3D 版の Check（`GroundCheck` など）は 2D のコライダーを検出しない

## [0.7.1] - 2026-11-23

### Added

- `MoveInputRelay`（`Unity.TinyCharacterController.Utility`）: 移動入力を `MoveControl` に渡す中継コンポーネント。入力の取得元を問わず `SetInput(Vector2)` で入力を受け取り、軸の制限と閾値を適用して `MoveControl.Move()` に渡す。無効にすると `MoveControl` にゼロを渡す。優先度と `MoveSpeed` は操作しない
- `PlayerInputMoveSource`（`Unity.TinyCharacterController.Extensions`）: `PlayerInput` の Vector2 アクション（既定は `Move`）を読み取り、`MoveInputRelay` に渡す標準の最小実装

### Changed

- `TinyCharacterController.InputSystem` アセンブリが `Utj.TinyCharacterController` を参照するようにした

### Fixed

- `PlayerInputMoveSource`: PlayerInput の Behavior が `Send Messages` / `Broadcast Messages` のとき、入力のたびに `MissingMethodException` が出ていた。内部のメソッド名 `OnMove` が、PlayerInput の送る `OnMove(InputValue)` と同じ名前になっていたため。メソッド名を変えた

### 使う側のプロジェクトでの注意

- `PlayerInputMoveSource` を含む `TinyCharacterController.InputSystem` アセンブリは、Scripting Define Symbols に `SUPPORT_TCC` がないとコンパイルされない。定義がないとエラーにはならず、コンポーネントが見つからない状態になる。`MoveInputRelay` にはこの条件はない
