# UI improvement brief for Codex: The Night Has Come

Reviewed: `Documents/Codex/2026-12-10/mai` (3D UI Prototype + UI & Motion Guide, midnight-blue version), and the current Unity menu code (`Assets/Scripts/FigmaMenu.cs`, `FigmaLabelHover.cs`, `FigmaCharacterCards.cs`, `MenuClassroomVideo.cs`).
Review lenses: Emil Kowalski design-engineering rules (motion, press/hover, polish) and UI UX Pro Max (hierarchy, states, consistency).

The prototype is a good base: the rainy classroom background, staggered menu entry, ease-out curves, press states and reduced-motion support are all right. Keep them. What follows is what to change, in priority order.

---

## Phase 1: fix the prototype (HTML), then show screenshots before touching Unity

### 1. It reads like a web app, not a horror game
- **Primary buttons** (Confirm, Start Game, Join, Next) are glossy light-blue gradients. They look like a SaaS dashboard and are the brightest thing on screen. Make them deep navy fill (`#14284A`) with a 1px ice-blue border (`#7FB8F0`) and ice-blue text; on hover, raise the border glow (`box-shadow: 0 0 18px #7FB8F055`). Only the single main action on a screen gets this style.
- **Remove website chrome**: the `GAME / PLAY` breadcrumbs and the moon logo + "Main menu" link at top. A game menu does not need a site header. Keep one Back control, bottom-left.
- **Key hints footer** (TAB / ENTER / ESC) can stay, but make it quieter (40% opacity) and use game wording: `ESC Back`, `ENTER Select`, `↑↓ Navigate`.
- **Add one warm danger accent** for anything Mafia or destructive (Mafia count, Leave lobby, Exit): muted blood-red `#B4434A`. Everything else stays blue. Right now nothing hints that the game is about killers.

### 2. Typography: four families, no system
Currently: a Times-like serif on Home, Georgia-like serif on inner pages, a sans for body, a monospace for labels.
- Display/headings: **Cormorant Garamond** (already in the Unity project at `Assets/Scripts/Resources/FigmaUI/CormorantGaramond.ttf`), so web and Unity match.
- Body and buttons: one clean sans (Inter).
- Monospace: **only** for lobby codes (`CNFWW`). Not for section eyebrows or key hints.
- Inner page titles ("Enter the lobby", "Character Selection") are ~110px and dominate the screen while the actual buttons are small. Cut titles to ~64px, and drop the one-line subtitle under each title unless it says something the title doesn't.

### 3. Home screen is the weakest screen
- The title is a plain serif with no treatment. Give it the Cormorant display face, wide letter-spacing, a faint ice-blue glow and a slow 4–6s "breathing" opacity (0.85 → 1).
- PLAY is bigger and a different colour from GAME OPTIONS and EXIT. Make all three the same size; show focus with a left marker line + slight right shift (6px), not by size.
- No hover state is visible on Home. Add: text brightens, marker line grows from 0 → 24px width, 160ms ease-out.

### 4. Layout: everything is crammed into the left 45%
Play, Browse and Waiting Room leave the right half empty except the background. Either centre the content block, or use the right side on purpose (e.g. Waiting Room: roster left, code + start right, both spanning the full width with equal gutters).

### 5. Character Selection
- **Two cards look highlighted at once**: Dylan has a white focus ring, Finn has the selected border + check. Make them clearly different: *focus* = thin white outline; *selected* = ice-blue border + lifted (translateY -6px) + check seal. Never the same weight.
- The big preview on the right repeats the selected card. Either remove it and enlarge the cards, or make it earn its space (character name + short trait line + 3D turntable in Unity).
- "02 / 02" pagination with three cards per page is fine, but the arrows look disabled even when active. Fix the contrast.
- Remove the floating "Finn selected" status text; the card state already says it.

### 6. Create Lobby
- The tilted "Session register" card just repeats the form values. Remove it, or turn it into the real lobby preview that becomes the Waiting Room card after Confirm (shared-element transition: it flies into place). Don't keep it as decoration.
- Add validation: Mafia must be fewer than half the players (3 Mafia needs at least 7 players). Disable the invalid choice and show why in one short line.

### 7. Waiting Room and Browse need real states
- Waiting Room: every player shows READY. Add a not-ready state, and keep Start Game disabled (with the reason, e.g. "Need 5 players") until the minimum is met. Only the host sees Start Game.
- Copy Code: show a short "Copied" confirmation on the button itself (swap text for 1.2s) instead of a toast.
- Browse: design the empty ("No public lobbies"), loading (skeleton rows) and error states. Refresh should spin its icon while loading.
- Drop the mobile layouts. This is a PC game.

### 8. Motion fixes (Emil rules)
- Keep `--out` easing, but check durations: page `arrive` is 420ms, too slow for a menu you click through often. Use 220–260ms. Keep the sweep veil only for the Play → Lobby and Lobby → Game moments, not every back/forward.
- Every pressable thing should scale to 0.97 on press (cards already do 0.985; buttons use translateY only). Use one press rule everywhere.
- Never animate from `scale(0)`. Seals and popovers start at 0.9–0.95 with opacity 0.
- Stagger stays at 40–50ms per item, max ~6 items.

---

## Phase 2: port to Unity (only after Phase 1 is approved)

Keep the existing networking hooks in `FigmaMenu.cs` working (`NetworkBootstrap.HostGame`, `JoinSpecificGame`, `LobbyBrowserManager` events). Change the presentation, not the flow.

1. **Use real TMP text, not baked PNG labels.** `FigmaMenuLabels` uses per-button PNG images (`MenuLabels/*.png`). Replace them with TMP text using a Cormorant Garamond SDF asset plus an Inter SDF asset. Baked labels blur at other resolutions and cannot change colour on hover.
2. **One tween helper** (or DOTween if allowed): ease-out cubic/quint, unscaled time. `FigmaLabelHover` currently uses `Mathf.MoveTowards`, which is linear. Replace it with an eased tween: hover 160ms, press 0.97 scale in 90ms, release 160ms.
3. **Screen transitions**: each screen root gets a `CanvasGroup`. Out: alpha 1→0 + 12px move, 160ms. In: alpha 0→1 + 18px rise, 240ms, then stagger children 45ms. Block input (`blocksRaycasts = false`) during the transition. `Show()` currently just calls `SetActive`.
4. **Panels**: 9-sliced sprites for the navy glass panels and buttons, not per-screen PNG mockups. The existing `MenuVideoGlass` shader can stay for the frosted panels.
5. **Performance**: `FigmaCharacterCardUpdater` calls `Refresh()` every `LateUpdate`, rewriting TMP text every frame. Refresh only on selection, focus or page change.
6. **Focus vs selection**: don't derive focus from `localScale > 1.001` (`FigmaCharacterCards.Refresh`). Track focus from `ISelectHandler`/pointer events explicitly.
7. **Keyboard + controller**: set explicit `Navigation` on buttons; Escape/B = Back on every screen.
8. **Main menu layout stays the same as the current Unity one**: keep the button positions saved in `ConnectScene` (Play / Game Options / Exit on the left). Restyle it, don't move it.

Deliver Phase 2 per screen (Main → Lobby → Create → Join → Browse → Character → Waiting), with a Game-view screenshot after each, so problems are caught one screen at a time.
