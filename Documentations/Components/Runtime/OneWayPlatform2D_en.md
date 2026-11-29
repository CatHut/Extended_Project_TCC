# OneWayPlatform2D

#### **Namespace**: Unity.TinyCharacterController.Modifier
---

## Summary:
`OneWayPlatform2D` is a marker component that makes a 2D collider a one-way platform (a pass-through floor). A character moved by `CharacterBrain2D`, `GroundCheck2D` and `HeadContactCheck2D` passes through the platform from the sides and from below, and can stand on its top surface. Add it to the GameObject that has the `Collider2D`.

## Features and Operation:
- **Standing Detection**: The platform is treated as ground only while the character's feet (the Transform position) are above the top surface minus `_tolerance`. The top surface is the top of the collider's bounds (`Collider2D.bounds.max.y`).
- **Platforms Moving Up**: The lower of the current top surface and the top surface at the end of the previous frame (`LateUpdate`) is used. When the platform moves up into the character's feet, the character is pushed up instead of falling through.
- **Handling in Each Component**:
  - `CharacterBrain2D`: Stops only a downward movement onto the top surface. When the capsule sinks into the platform, it is pushed straight up only while the character can stand on it (overlaps with other colliders are resolved first, so a character pressed down by a ceiling falls through the platform).
  - `GroundCheck2D`: Treats the platform as ground only while the character can stand on it.
  - `HeadContactCheck2D`: Ignores the platform.
- **Moving Platforms**: Add `MovePlatform` to the platform and `MoveWithPlatform` to the character, and the character moves with the platform it stands on. Move the platform before `MoveWithPlatform` reads its movement (a `DefaultExecutionOrder` lower than -101; `MovePlatform` uses -200). If the platform moves later, the character follows it one frame late.

## Notes:
- Rotated platforms and slopes are not supported (the top surface is the top of the bounds).
- Unity's `PlatformEffector2D` affects contacts in the physics simulation, and does not affect the 2D character components, which use `Physics2D` queries.
- It does not work with the 3D components (`CharacterBrain`, `GroundCheck` and so on).

## Properties
| Name | Description |
|------------------|------|
| `_tolerance` | How far below the top surface the character's feet can be and still stand on the platform. Default 0.05. |
| `Tolerance` | Gets or sets `_tolerance`. |
| `Top` | The height of the top surface (the top of the collider's bounds). |

## Methods
| Name | Function |
|------------------|------|
| ``public bool`` CanStandOn(float feetY) | Returns whether a character whose feet are at `feetY` stands on the platform instead of passing through it. |
