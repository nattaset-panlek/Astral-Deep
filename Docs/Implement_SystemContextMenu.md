# Implement: System Zoom, Context Menu, Warp Toggle, Celestial Icons

Status (updated 2026-12-09): built 2026-12-06 as `tasks.md` `UI.7-FlightNavigation` (zoom, context menu, warp exit, icons). The items below are the original plan and were not checked one by one against the code.

## 1. Zoom out to the whole system
- Raise the camera's max zoom distance from a few km up to the system's outer orbit × 1.2. Calculate it from `SolarSystemBuilder.Bodies` (the largest |Position - star|).
- Zoom on a log scale, `distance *= pow(k, scroll)`, so one wheel tick feels the same at 10 m and at 50 AU.
- Past ~5,000 km the SystemCamera (overlay) only shows the ship, so the view is mostly the scaled camera. This needs no extra code because `Sync` already places everything relative to the camera.
- Raise the scaled camera's far plane to suit (system radius × Scale ≈ 1e5–1e7 units). If the depth flickers, scale it with the zoom.

## 2. Remove the movement limit
- Find and remove the clamp on ship travel distance (Ship / PlayerPilot / SystemViewMode). Floating origin (`SystemSpace.Rebase`) already handles large distances.

## 3. Right-click context menu (EVE-style)
- Right-click on a celestial's icon or the body itself: open the menu at the mouse position.
- Right-click on empty space: open a menu with only "Fly here" / "Stop".
- Items for a body:
  - Approach: fly normally toward the body and stop at its surface clearance.
  - Orbit at 10 / 50 / 100 km: circular orbit around the body (new `OrbitCommand` in Ship).
  - Warp to 0 / 10 / 50 / 100 km: replaces keys `1-4` + `G`.
  - Set as target: replaces `[ ]`.
  - Show info: name, kind, radius, distance.
- Left-click outside the menu, or press Esc: close the menu. Esc closes the menu first, before it can leave the system.
- Use the "Context menu" component from the `astral-deep-ui` skill (FigCraft) → UI Toolkit/uGUI in the same style as `MoveOrderHud`.
- Commands go through `WarpController.TryBegin` / Ship commands, following the rule that no script mutates another script's state.

## 4. Warp mode toggle button
- Name: **"Warp Drive"**: one HUD button (+ key `G`).
  - Not in warp, with a target: warp at the last chosen landing distance.
  - In warp: **Drop out of warp**. Slow down by the `WarpProfile` deceleration phase from the current speed, then stop.
- Requires adding `WarpController.RequestExit()`: start the deceleration from `Speed` immediately.

## 5. Icons for celestials and the player ship (FlightHud)
- FlightHud draws a screen-space icon per body each frame:
  - Project the position with the scaled camera, `WorldToScreenPoint((body - cam) * Scale)`.
  - The icon shape follows `CelestialKind`, with the name and distance (`DistanceUnits.Format`) next to it.
  - Hide icons behind the camera. The icon is the click target for left (select) and right (menu).
- Player ship icon: show it only when the camera distance from the ship is above ~50 km (fade from 20 to 50 km); hide it when close.

## 6. Tests
- Zoom: max distance comes from Bodies.
- `WarpController.RequestExit` stops without overshoot.
- Context menu: closes on a left click outside it.
- Ship icon: visible or hidden at the right zoom distances.
