# Design System: Voice Spell Multiplayer

> Art direction for the selected style: **밤의 룬 아레나**.
> This document follows the 9-section awesome-design-md convention and is paired with `preview.html`.

## 1. Visual Theme & Atmosphere

Voice Spell Multiplayer should feel like a small, dangerous arena hidden under a moonless forest canopy. The world is dark, but not empty black: it has moss, damp stone, scorched soil, and warm charcoal undertones. Players should feel that they are listening as much as looking. Darkness is the stage; magic is the readable signal.

The visual priority is immediate gameplay comprehension. Fire, frost, mana, HP damage, slime, and level-up choices must read apart at a glance, even while four players are moving and talking. The game should never bury important information inside decorative fantasy texture. Every glow, trail, outline, and UI panel exists to help the player understand danger, opportunity, and exposure.

The mood is tactical dark fantasy rather than gothic ornament. The UI is compact, calm, and slightly warm. Magic VFX can be vivid, but surfaces and panels stay restrained. The strongest image is a dark green-black arena where a blue crystal rotates near the ground, a warm orange projectile crosses the screen, and a distant player's voice gives away their position.

**Key Characteristics:**
- Dark grove and ruined-arena atmosphere with warm black and moss undertones.
- High-readability elemental colors: fire orange, frost cyan, mana blue, slime green, danger red.
- Compact HUD that avoids covering the 3D sound-reading play space.
- Glowing VFX with disciplined color roles; accents are signals, not background fills.
- Soft rings, thin borders, and low-opacity panels instead of heavy decorative frames.

## 2. Color Palette & Roles

### Primary
- **Deep Grove** (`#101816`): Main world mood, loading screens, dark UI canvas.
- **Ember Orange** (`#E95B35`): Fire spell identity, fire projectile core, fire upgrade highlights.

### Secondary & Accent
- **Frost Cyan** (`#7FD8FF`): Ice spell identity, slow effect, frost projectile edge glow.
- **Mana Blue** (`#5A7CFF`): Mana bar, mana crystal glow, XP pickup affordance.
- **Slime Green** (`#8ECF59`): Slime monsters, valid pickup pulse, PvE growth signal.
- **Rune Gold** (`#C9A45B`): Rare emphasis, winner highlight, selected-card rim.

### Surface & Background
- **Moss Shadow** (`#18221F`): Gameplay panels, dark card surfaces, modal body.
- **Warm Charcoal** (`#242A26`): Elevated dark panels, button surfaces, tabs.
- **Rune Border** (`#2F3A35`): Standard border, HUD divider, card outline.
- **Mist Overlay** (`rgba(16, 24, 22, 0.72)`): In-game overlay panels with backdrop blur when available.

### Neutrals & Text
- **Parchment Text** (`#E8DDC8`): Primary UI text on dark backgrounds.
- **Warm Silver** (`#B0AEA5`): Secondary labels, descriptions, cooldown text.
- **Stone Muted** (`#7D8278`): Disabled states, inactive tabs, footnotes.
- **Black Root** (`#090D0C`): Deepest shadow, modal scrim, non-interactive background.

### Semantic
- **Error / Damage** (`#D83D3D`): HP loss, lethal warnings, invalid spell feedback.
- **Success / Pickup** (`#8ECF59`): XP pickup, valid selection, ready state.
- **Warning / Exposure** (`#F3A43B`): low mana, time pressure, voice exposure hints.
- **Focus** (`#7FD8FF`): keyboard/controller focus ring and active card outline.

### Gradient System

Use gradients only for VFX and atmospheric world lighting, not for standard UI panels. Fire may blend `#FFD08A -> #E95B35 -> #7A2419`; frost may blend `#E7FBFF -> #7FD8FF -> #2E6D94`; mana may blend `#D7E0FF -> #5A7CFF -> #253B9B`. UI surfaces remain flat, translucent, or ring-bordered.

## 3. Typography Rules

### Font Family
- **Headline**: `Cinzel`, fallback: `Georgia, serif`
- **Body / UI**: `Pretendard`, fallback: `Noto Sans KR, Inter, system-ui, sans-serif`
- **Code / Debug**: `JetBrains Mono`, fallback: `Consolas, monospace`

### Hierarchy

| Role | Font | Size | Weight | Line Height | Letter Spacing | Notes |
|------|------|------|--------|-------------|----------------|-------|
| Display | Cinzel | 56px | 700 | 1.05 | 0 | Result screen, title screen only |
| Heading 1 | Cinzel | 40px | 700 | 1.10 | 0 | Major menu headings |
| Heading 2 | Pretendard | 28px | 700 | 1.20 | 0 | Modal headings, round state |
| Heading 3 | Pretendard | 20px | 700 | 1.25 | 0 | Card titles, spell names |
| Body Large | Pretendard | 18px | 500 | 1.45 | 0 | Descriptive UI copy |
| Body | Pretendard | 16px | 400 | 1.50 | 0 | Standard UI text |
| Body Small | Pretendard | 14px | 400 | 1.45 | 0 | Secondary labels |
| Caption | Pretendard | 12px | 500 | 1.30 | 0 | Cooldowns, metadata |
| Label | Pretendard | 11px | 700 | 1.20 | 0.4px | Short uppercase labels |

### Principles
- Use decorative serif only for title, winner, and major magical moments.
- All combat-critical text uses sans-serif for fast Korean readability.
- Do not scale text with viewport width. Use fixed responsive steps.
- Keep letter spacing at 0 for Korean UI except tiny uppercase English labels.

## 4. Component Stylings

### Buttons

**Primary**
- Background: `#E95B35`
- Text: `#101816` or `#FFF7EA` depending on contrast context.
- Padding: `12px 18px`
- Radius: `8px`
- Shadow: `0 0 18px rgba(233, 91, 53, 0.28)`
- Hover: brighten to `#FF7A45`, add 1px ember ring.

**Secondary**
- Background: `rgba(36, 42, 38, 0.86)`
- Text: `#E8DDC8`
- Padding: `10px 16px`
- Radius: `8px`
- Border: `1px solid #2F3A35`
- Hover: border shifts to `#7FD8FF` when navigable.

**Ghost**
- Background: `transparent`
- Text: `#B0AEA5`
- Hover: `rgba(127, 216, 255, 0.10)` fill with `#7FD8FF` text.

**Destructive**
- Background: `#D83D3D`
- Text: `#FFF7EA`
- Use only for leaving match, fatal warnings, and destructive confirmations.

### Cards & Containers
- Background: `rgba(24, 34, 31, 0.88)`
- Border: `1px solid #2F3A35`
- Radius: `8px`
- Shadow: `0 12px 36px rgba(0, 0, 0, 0.28)`
- Internal padding: `20px` for menu cards, `12px` for compact HUD cards.

### Inputs & Forms
- Background: `rgba(9, 13, 12, 0.72)`
- Text: `#E8DDC8`
- Border: `1px solid #2F3A35`
- Focus: `0 0 0 2px rgba(127, 216, 255, 0.55)`
- Radius: `8px`
- Padding: `10px 12px`

### Navigation
- Background: `rgba(9, 13, 12, 0.78)` with blur when available.
- Logo: Parchment text with ember accent mark.
- Links: `#B0AEA5`; hover `#E8DDC8`.
- CTA: Ember button for "Start" or "Ready".
- Border: bottom `1px solid rgba(47, 58, 53, 0.88)`.

### Distinctive Components

**HUD Bars**
- HP: red fill `#D83D3D`, dark red trailing damage shadow.
- MP: blue fill `#5A7CFF`, cyan edge glow.
- XP: slim bottom bar, `#8ECF59` fill with small mana-blue spark at the leading edge.
- Bars should be stable in width and never resize based on text.

**Spell Cards**
- Fire card: ember top stripe and warm projectile icon.
- Frost card: cyan top stripe and crystalline edge.
- Selected state: 2px Rune Gold ring plus a faint elemental glow.
- Locked/disabled state: desaturate, lower opacity, keep text readable.

**Voice Exposure Ring**
- Optional v1+ UI helper. A thin screen-edge ring or radial pulse may appear only when the local player is transmitting.
- It must not show enemy positions. It represents "I am making noise", not "enemy is here".

**Mana Crystal Pickup**
- Small blue cube or shard, slow rotation, soft `#5A7CFF` core and `#7FD8FF` rim light.
- The pickup silhouette must remain visible on grass, stone, and shadow.

## 5. Layout Principles

### Spacing System
- Base unit: `8px`
- Scale: `4, 8, 12, 16, 20, 24, 32, 48, 64`
- Section vertical spacing: `48-64px` for menus, compact margins for combat HUD.

### Grid & Container
- Max menu container width: `1120px`, centered.
- Level-up options: fixed 3-card column or row depending on viewport, with equal card heights.
- In-game HUD: anchored to edges; never use central cards during active combat except level-up choices.
- Keep a 24px safe margin from screen edges on desktop and 12-16px on small screens.

### Whitespace Philosophy
- Menus can breathe; combat cannot. Use generous spacing on title/start/result screens, compact grouping during play.
- Preserve the center of the screen for aiming, movement, spell VFX, and enemy silhouettes.

### Border Radius Scale
- Sharp (`2px`): tiny ticks, reticles, dividers.
- Subtle (`4px`): bar fills, stat chips.
- Standard (`8px`): buttons, spell cards, panels.
- Generous (`12px`): modal containers and large selection cards.
- Very rounded (`999px`): pills, circular timers, small badges only.

## 6. Depth & Elevation

| Level | Treatment | Use |
|-------|-----------|-----|
| 0 Flat | no shadow, no border | world surfaces, non-interactive backgrounds |
| 1 Contained | `1px solid #2F3A35` | HUD panels, inactive cards |
| 2 Ring | `0 0 0 1px rgba(127,216,255,.45)` | focus, hover, navigable controls |
| 3 Glow | `0 0 18px rgba(element,.28)` | elemental cards, ready state |
| 4 Lift | `0 12px 36px rgba(0,0,0,.28)` | modal overlays, result screen |

**Shadow Philosophy**: depth is mostly color contrast plus a thin ring. Heavy shadows make the UI feel like web cards pasted over a game. Use lift only for menus and modal screens. Gameplay information should sit close to the screen plane.

## 7. Do's and Don'ts

### Do
- Keep the world dark and low saturation so magic colors read instantly.
- Use fire, frost, mana, slime, and danger colors consistently.
- Put combat HUD on screen edges and preserve the center.
- Use glow for VFX and active states, not for every panel.
- Keep level-up and start-spell cards equal in size to prevent layout shifting.
- Make pickups readable by silhouette first, glow second.

### Don't
- Don't add minimap enemy indicators, arrows, or visual enemy-callout systems.
- Don't use text input backup as a visual feature; voice is the identity.
- Don't fill large UI panels with saturated fire/frost colors.
- Don't use ornate fantasy frames around every HUD element.
- Don't use low-contrast gray text on dark panels.
- Don't introduce beige parchment as the main in-game surface; save warmth for text and selected moments.

## 8. Responsive Behavior

### Breakpoints

| Name | Width | Key Changes |
|------|-------|-------------|
| Small Mobile | <479px | Preview/reference only; stack cards, reduce hero title |
| Mobile | 479-767px | Single-column preview layout, 44px touch targets |
| Tablet | 768-991px | Two-column component grids, HUD examples stay fixed |
| Desktop | 992px+ | Full preview layout, 3-card spell selections |

### Touch Targets
- Minimum 44x44px for preview controls and menu buttons.
- In Unity PC build, mouse targets should still be at least 36px high.
- Level-up cards should be clickable across the whole card area.

### Collapsing Strategy
- Start spell cards: 2 columns on desktop, 1 column on narrow screens.
- Level-up cards: 3 columns on desktop, stack vertically in preview/mobile contexts.
- HUD bars keep stable dimensions and hide secondary labels before shrinking core bars.

## 9. Agent Prompt Guide

### Quick Color Reference
- Brand CTA: "Ember Orange `#E95B35`"
- Page Background: "Deep Grove `#101816`"
- Card Surface: "Moss Shadow `#18221F`"
- Primary Text: "Parchment Text `#E8DDC8`"
- Secondary Text: "Warm Silver `#B0AEA5`"
- Borders: "Rune Border `#2F3A35`"

### Example Component Prompts

1. **Title screen**: "Create a dark fantasy game title screen on Deep Grove `#101816`, with a restrained Cinzel-style title in Parchment Text, ember primary CTA, frost secondary CTA, and faint mana-blue crystal glow behind the arena."

2. **Spell selection card**: "Design two equal-height spell cards on Moss Shadow `#18221F`: Fire uses Ember Orange top stripe and warm glow, Frost uses Frost Cyan top stripe and cool rim. Text is Pretendard, high contrast, 8px radius."

3. **Combat HUD**: "Build compact edge-anchored HUD bars: HP red, MP mana blue, XP green. Use dark translucent panels, thin Rune Border, no central obstruction."

4. **Level-up options**: "Create three right-side level-up cards with 5-second timer, equal dimensions, selected state in Rune Gold, and elemental accent color only on the top stripe and icon glow."

5. **Pickup**: "Create a small rotating mana crystal: blue core `#5A7CFF`, cyan rim `#7FD8FF`, dark outline for silhouette readability, soft glow but no large bloom cloud."

### Iteration Guide

1. Check whether every bright color is communicating gameplay information.
2. Check whether the center of the screen remains visually clear.
3. Check whether fire/frost/mana/slime/danger are impossible to confuse.
4. Reduce ornament before reducing contrast.
5. When unsure, choose readability over fantasy decoration.
