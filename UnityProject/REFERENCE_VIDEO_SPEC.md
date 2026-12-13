# Diva Simulator — video reference specification

This file records details observed directly in the user-uploaded reference videos on 2026-12-14. Use it in future chats when the user says “videodaki gibi”. It is a visual/UX reference, not permission to copy third-party game assets, logos, characters, maps, or UI artwork. Recreate the ideas with original assets.

## Video: 1000293520.mp4 — neighborhood-life simulation (15.46 s, 1920×864)
Observed details:
- Third-person, over-the-shoulder camera following a human-like 3D character.
- Broad paved pedestrian plaza connected to asphalt streets; visible curb edges, sidewalks, and crosswalk/road markings.
- Multi-storey warm-toned apartment blocks with ground-floor storefronts, shop signs, doors, and windows.
- Street trees with full leafy crowns; wooden benches; street lamps; a central circular fountain.
- Small circular minimap at upper-left with player/location markers.
- Upper-right time/day display and a currency balance.
- Mobile touch controls: left-side movement joystick; right-side contextual/action controls.
- Vehicle/motorbike riding is shown, with speed readout and separate steering/throttle/brake-style controls.
- Locations/area labels appear during movement (examples visible: “ÇARŞI”, “MAHALLE”, “MEYDAN”).
- Character can move on foot, ride a motorbike, and interact with street furniture/vehicles.
- A collision/fall moment is shown; movement and vehicle handling should be tested, not assumed.

## Video: 1000293136.mp4 — Brawl Stars menu/profile/roster reference (52.76 s, 1920×864)
Observed details:
- Landscape orientation throughout.
- Main menu has a prominent centered character showcase against a colorful 3D/illustrated backdrop.
- Top bar contains player profile/name, currencies, and navigation.
- Side navigation includes friends/social, inbox/notifications, and other destinations.
- Large, high-contrast primary Play button and current game mode/event card near the lower-right.
- Character roster screen uses a dense multi-column grid of character cards with portraits and small progression/power indicators.
- Profile and trophy progression are visible.
- Leaderboard has separate tabs/categories and ranked player rows.
- A settings/menu overlay appears as a centered list of clearly separated buttons.
- A character unlock/selection screen includes a large character preview, descriptive text, and a prominent action button.

## Video: 1000293139.mp4 — match gameplay / character roster (61.57 s, 1280×576 source)
Observed across evenly spaced sampled frames:
- A loading/progress screen leads into a character roster and then an active top-down arena match.
- Arena uses a compact rectangular map with walls, bushes, destructible-looking obstacles, and colored ground zones.
- Match HUD shows remaining-player count and a chat button.
- Touch layout: movement joystick at lower-left; attack/super/action controls on the right.
- Player characters are small and clearly color-coded against the arena.
- A character roster screen uses a dense grid of character portraits.
- Treat these as menu/control-layout references only; do not copy protected characters, names, maps, logos, or UI artwork.

## Diva-specific implementation rules requested by the user
- Shops must be visually opaque from outside: exterior windows/doors must show a deliberately assigned 2D image/texture, not the live interior.
- From inside a shop, the exterior world must not be visible through windows/doors: show a separate 2D exterior/backdrop image, not a live view.
- Keep the mobile game in landscape orientation.
- Build original 3D neighborhood assets and character models/animations; do not use copied Brawl Stars or reference-game artwork.
- Prioritize mobile controls, readable HUD, minimap, day/time, money, area labels, shops, pedestrians, and optional vehicle controls.
- Performance is a requirement: use low-poly/mobile-ready assets, shared materials, batching/instancing where appropriate, limited real-time lights/shadows, pooling, and device profiling.

## Important implementation status caveat
This document only captures reference observations and requested design rules. It does not mean the features are already implemented, tested, or complete.
