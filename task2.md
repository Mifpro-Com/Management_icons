# TASK: Fix Desktop Widget Visibility on Windows Show Desktop

## Background
The Desktop Icons Management application is already developed and functional.

However, there is one issue:

When the user presses **Win + D (Show Desktop)**, the application window is also minimized or hidden.

The desired behavior is for the application to remain visible as part of the Windows desktop.

## Objective
Modify the existing application window behavior so that all desktop management boxes (Development, Utility, etc.) remain visible when Windows Show Desktop is activated.

## Requirements

1. Pressing `Win + D` must not hide or minimize the application.
2. The application must remain visible on the Windows desktop.
3. The application must stay behind other running application windows.
4. Normal Windows desktop icons must remain accessible and clickable.
5. The application must remain interactive (mouse clicks, drag, and other existing interactions).
6. When another application is opened, the desktop management application must stay in the background.
7. When all application windows are minimized, the desktop management application must become visible again.
8. Preserve all existing features and UI designs.

## Technical Direction

Investigate Windows Desktop Layer integration.

If the application uses C# WinForms or WPF, investigate the following Windows APIs:

- `FindWindow`
- `FindWindowEx`
- `SetParent`
- `SetWindowLong`
- `SendMessageTimeout`

Investigate the Windows desktop hierarchy:

- `Progman`
- `WorkerW`
- `SHELLDLL_DefView`

Consider attaching the application window to the appropriate desktop `WorkerW` layer.

Choose the implementation compatible with the existing application architecture.

## Restrictions

- DO NOT recreate the application.
- DO NOT rewrite existing features.
- DO NOT change the existing UI design.
- DO NOT change icon management functionality.
- DO NOT use `TopMost = true` as the solution.
- DO NOT use timer-based window restoration workarounds.
- DO NOT simulate Win + D keyboard events.
- Only modify the window integration and lifecycle code required to achieve the objective.

## Testing

Verify the following scenarios:

| Scenario | Expected Result |
|---|---|
| Press Win + D | Application remains visible |
| Open another application | Application stays behind it |
| Minimize another application | Application becomes visible |
| Click Windows desktop icons | Icons remain accessible |
| Drag desktop management boxes | Existing interactions still work |
| Restart Windows Explorer | Application recovers correctly |
| Restart the application | Desktop integration works again |

## Final Instructions

1. Inspect the existing source code before making changes.
2. Identify the current window framework and architecture.
3. Explain the root cause of the Win + D behavior.
4. Implement the smallest possible modification.
5. Do not introduce unnecessary dependencies.
6. Build and verify the application.
7. Report which files were modified and what changes were made.

**Priority:** Fix Win + D visibility without affecting any existing functionality.