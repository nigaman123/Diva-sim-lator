# Diva Simulator — implementation handoff (2026-12-14)

Read this file and `REFERENCE_VIDEO_SPEC.md` before continuing work in another chat.

## Verified video references
- The source videos are mounted in the original conversation only; use `REFERENCE_VIDEO_SPEC.md` as the durable description.
- `1000293520.mp4`: neighborhood-life simulation: third-person character, paved square and asphalt roads, apartment/shop blocks, fountain, trees, benches, streetlights, minimap, time/currency HUD, on-foot and motorbike touch controls.
- `1000293136.mp4`: Brawl Stars-style main menu, player profile/currencies, mode card, character roster, leaderboard, store, social/friends and settings screens. Recreate only broad UX ideas with original art.
- `1000293139.mp4`: loading/roster transition and top-down arena match with left joystick and right-side action buttons. This is a separate gameplay reference.
- User-requested shop rule: exterior and interior views must both be opaque; each side should display its own 2D image rather than showing the live opposite side.

## Changes committed
- `UnityProject/REFERENCE_VIDEO_SPEC.md`: verified visual/UX reference notes.
- `UnityProject/Assets/Scripts/DivaCloudSave.cs`: local-first PlayerPrefs save and optional Worker GET/PUT synchronization.
- `UnityProject/Assets/Scripts/DivaGameplaySystems.cs`: loads local/cloud wallet+inventory and saves after job rewards and purchases.
- `cloud-save/src/index.js`, `cloud-save/wrangler.toml`, `cloud-save/README.md`: Cloudflare Worker + KV scaffold and deployment instructions.
- `project.godot`: enables ETC2/ASTC import as a workaround for blank Android export configuration errors.

## Not complete — do not claim otherwise
- Cloud save is NOT live: Worker has not been deployed, KV namespace ID is a placeholder, and `WorkerUrl` in `DivaCloudSave.cs` is blank. Current progress persistence is local only.
- Shop façades now have an opaque generated 2D display and a doorway; shop entry creates a separate enclosed room with a generated illustrated backdrop and an exit to the selected storefront. These are still basic procedural placeholder interiors, not detailed furnished/photo-real rooms, and the doorway/camera/controller transition needs a Unity device test.
- High-quality rigged 3D character models and real walk/run animation clips are NOT implemented; current characters are primitive meshes.
- No real-device performance profiling or Android gameplay test has been completed.
- The temporary generated app icon is not a final custom Diva logo.
- No validated Unity APK is available.

## Build pipeline distinction
- `.github/workflows/android.yml` currently builds the **Godot project at repository root**, not `UnityProject/`.
- Latest confirmed completed workflow (run 49177207030): Android SDK setup and SDK package install succeeded; Godot download, template install, editor import succeeded; Android export failed with a blank configuration error.
- The likely cause was ETC2/ASTC import disabled. This was enabled in `project.godot` in commit 5dfc916fb5cb04f545f38929fa128e2b4b9f4003.
- A new run was queued after that change: 49178031807. Check its final result before claiming export success.
- The Unity project is built through the user's Unity Cloud Build configuration, not the root Godot workflow. These two build paths must not be confused.

## Next implementation order
1. Check run 49178031807 result and read export logs if it still fails.
2. Improve the placeholder shop interiors with original products, shelves and checkout interactions; verify that the doorway, camera and CharacterController transition work on Android.
3. Replace the current stylized procedural cockroach meshes with optional higher-quality original mobile-ready models and proper animation clips.
4. Deploy Worker with the user's Cloudflare account, set WorkerUrl, then test save/load on two app sessions and offline fallback.
5. Add mobile performance budgets (shared materials, object pooling/instancing, limited shadows, LOD/culling) and test on the actual Android device.
6. Validate Unity compile/build and test portrait/landscape startup, UI touch, shop interactions, persistence and performance before sharing an APK.

## Verification honesty
Static source inspection is not a Unity compile. A green Godot workflow is not a Unity build. A configured Worker is not a deployed Worker. Never claim "100% identical", "error-free", or "tested on device" without evidence.


## 2026-12-14 mobile prototype updates (source changes committed)
- `DivaWorldBootstrap.cs`: the player avatar is now styled after the viral radio-cockroach meme (six-legged cockroach body, oversized eyes, long animated antennae, sleeveless top, handheld radio, and Diva's pink bandana). The front limb pair bends up to hold the radio; the remaining legs support the crouched pose. The joystick movement remains normalized against its full touch area. Shop windows use an opaque illustrated 2D display and the ground floor has an entrance gap.
- `DivaGameplaySystems.cs`: all eight neighbourhood characters are cockroaches with different shell colours and individual accessories; three are named rival divas. NPCs have six legs, antennae and light wandering/animation. A story button exposes a seven-part “become the neighbourhood's top diva” story. The opening three delivery chapters pay 150 TL each; repeatable jobs continue to pay 150 TL. The “BEN DİVAYIM, PARA VER!” button asks the nearest ordinary NPC for a tip; each NPC may refuse or give 25, 50 or 75 TL, with a per-NPC cooldown. Rival encounters are non-violent stage/style competitions; winning grants 150 TL and fame.
- `DivaCloudSave.cs` and `cloud-save/src/index.js`: local and Worker save schemas now include money, inventory, fame, story chapter and the number of rival divas beaten. The Worker validates and bounds the new fields. Shop purchases preserve story progress rather than resetting the new fields.
- The visual style now follows the viral “İki gözüm, şuraları bi aydınlat hele” cockroach meme: oversized eyes, long antennae, sleeveless tops, handheld radios, and individual shell colours/accessories. Diva has a white top visible from front and rear, pink bandana and radio aligned to the right foreclaw. NPCs use varied shirt colours, radio props and articulated forelimbs. All characters remain six-legged cockroaches.
- The character and NPCs are still procedural primitive-based meshes and procedural transform animations, not imported professional models or rigged animation clips. Window/backdrop artwork is generated 2D illustration, not photography.
- Static source checks verified required methods, reward values, NPC count, no remaining human-avatar build in these scripts, and balanced braces. These checks are not a C# compiler. No Unity Editor compile, Android build, or phone playtest was run during these edits.
- Cloud saving is still not live: `WorkerUrl` is blank and the Cloudflare Worker/KV deployment is not configured. The new progression data currently saves locally through PlayerPrefs; the Worker code is prepared for the expanded record but is not deployed or tested.

## 2026-12-14 follow-up bugfix batch (nine reported issues)
- Issue 1: joystick RectTransform now uses a center pivot and center position; local input maps both negative and positive axes. Its 64px handle and 51px travel radius are matched to the 166px base.
- Issue 2: shop buildings moved to X=±44. Their 9-unit width begins at |X|=39.5, beyond the road edge at |X|=38. The interaction scan now uses the real door leaf coordinates (front offset 4.68, Z offset -2.55).
- Issue 3: indoor camera snaps to an offset that remains inside the 8-unit shop room; exterior offset is restored on exit. The illustrated Quad is rotated to face inward.
- Issue 4: the player's radio is parented to the right front-limb pivot, and NPC radios are parented to their right front-limb pivots. White/coloured vest back panels have been moved onto the shell's rear surface for the third-person camera.
- Issue 5: five ordinary NPCs now follow small closed waypoint loops, face their travel direction, and use alternating six-leg walk swings. Rival NPCs stay near their showcase positions but idle-animate.
- Issue 6: rival style scores now include randomized player and rival ranges that can produce losses; later rivals have higher thresholds. The earlier deterministic auto-win has been removed.
- Issue 7: purchases increment separate water, snack and bag counts. Shop UI shows the counts; PlayerPrefs and Worker record schemas persist them independently while retaining the aggregate inventory counter.
- Issue 8: Worker validates UUIDs, storage binding, payload size, integer ranges and corrupt saved records. CloudSave now pushes a newer local revision when the cloud is empty/older. Node tests and a GitHub Actions workflow were added. **Live cloud sync is still blocked** until a real Cloudflare KV namespace ID replaces the placeholder in `cloud-save/wrangler.toml`, the Worker is deployed, and its URL is set in `DivaCloudSave.WorkerUrl`.
- Issue 9: dialog and shop panels now lock character movement; a full-screen translucent panel prevents taps on the underlying movement/interaction controls. Closing a normal dialog unlocks movement; exiting a shop returns to the exterior and keeps the lock until the exit message is closed.
- Static source checks passed for balanced delimiters and cross-file method/data-field references. Cloud Worker GitHub Actions run 49219993385 completed its syntax-check and test steps successfully. These are not a Unity C# compile or Android device test.


## 2026-12-14 feature expansion — camera, map, jobs, menu and contest

- `DivaWorldBootstrap.cs`: the mobile camera can orbit by dragging on the right side of the screen; vertical orbit is clamped. A short non-verbal, procedurally generated footstep sound plays while the player moves. No character voice clips are added. The sound can be toggled in settings.
- `DivaGameplaySystems.cs`: the game now opens on a menu with Continue, Settings, Neighbourhood, Diva Contest and Notebook sections. Settings offer the available Unity quality levels and footstep toggle.
- The neighbourhood map is a clickable schematic map. Tapping a location creates a world-space beacon; the player can clear it from the map, and reaching within the arrival radius removes it and displays “HEDEFE VARDIN!”. This is a destination marker, not automatic pathfinding/autowalk.
- Shop interiors now create a shopkeeper character; each of ten stores has a named owner and individual dialogue. Players can ask for delivery jobs; finishing a job grants 150 TL plus fame and increases that owner's affinity. Affinity values are saved locally and included in Worker payloads.
- The 10-person contest is interactive: player chooses a pose, elegant turn and audience greeting over three rounds; results are ranked against nine NPC contestants. A simple procedural runway and nine cloned roach visuals are used for the contest, with a short camera cinematic and rewards for first place / top three.
- The notebook currently displays wallet, fame, rival-crown progress, current job and a zero-balance debt status. A loan/borrowing/repayment mechanic is **not** implemented yet.
- `DivaCloudSave.cs`, `cloud-save/src/index.js`, and tests now persist and validate ten shopkeeper affinity values. Worker tests passed in GitHub Actions run 49221271021. A test assertion that compared arrays by object identity was found and corrected.
- A manual workflow `.github/workflows/deploy-cloud-save.yml` was added. Live cloud saving is **still not active** until the user configures the four repository Actions secrets (Cloudflare API token, account ID, KV namespace ID, Worker URL ending in `/save`) and runs “Deploy Diva cloud save”. The workflow then deploys Worker, writes the Worker URL into Unity source, and commits config. An Android Unity rebuild and actual device sync test are still required.
- Static source delimiter checks passed after the code changes. This repository connection does not provide a Unity C# compiler/editor. No Unity Editor compile, Unity Cloud Build, actual Android gameplay test, or real Cloudflare deployment was performed. The separate root Android workflow is for the existing Godot project, not `UnityProject/`.

## 2026-12-14 follow-up — slower shop relationships, unique stores, varied jobs and debt

- The ten physical storefronts now have ten different names and accent colours, with matching 3D sign text. Shop interiors are differentiated by their trade: grocery shelves / produce and checkout, barber chairs and mirrors, tea/cafe tables and cups, boutique clothing racks, accessory stands, bakery oven/trays and bookcases.
- Shopkeeper affinity no longer jumps rapidly. The first conversation gives no points; after that, a conversation can add at most +1 affinity per store every five minutes, and completing that store's job adds +2. The five-minute conversation cooldown is stored in local PlayerPrefs so restarting the app does not reset it. Affinity remains clamped to 0–100 and saved in local/cloud data.
- The ten shops now give distinct work. Some require a single delivery, some require two deliveries to different neighbours, and the barbershop/cafe/hairdresser/bookshop jobs require 3–4 separate cleanup/arrangement interactions. Cleanup targets are placed outside the shop walls, require approaching each target individually, and use different visual debris by store type.
- All regular and shop job rewards are bounded to 140–160 TL inclusive. Easy delivery rewards are 140–150 TL, two-stop delivery rewards are 146–156 TL, and harder cleanup rewards are 150–160 TL. The reward is shown before accepting the job. A second job cannot be accepted while one is active.
- Story delivery tasks also use a random reward in the 140–160 TL range. Story chapter advancement only occurs for story jobs, not for shopkeeper work.
- The notebook now has a small in-game loan feature: borrow 300 TL once while debt is zero, with 330 TL due; repay the full amount from the wallet. Debt is included in PlayerPrefs, Unity cloud payloads and the Cloudflare Worker validation schema.
- Worker tests were expanded for debt default, round-trip and range validation. GitHub Actions run after the debt schema/test update (commit cf81846d0597deb77c8e3969ecc3e0361cc32102) succeeded. This validates Worker code against a simulated KV store only.
- Cloudflare deploy workflow now creates or reuses the KV namespace automatically and detects the account's workers.dev subdomain. It needs only the repository Actions secrets CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID, plus an enabled workers.dev subdomain. Live sync still requires someone with access to the Cloudflare account to add these secrets and manually run the workflow; no Cloudflare credentials were supplied here.
- Static checks are not a Unity compile. No Unity Editor compile, Unity Cloud Build, Android device playtest, or live Cloudflare deployment has been completed.

## 2026-12-14 final neighborhood polish pass
- Corrected the physical storefront index mapping: left-side and right-side buildings now use different indices 0–4 and 5–9, so all ten signs, accent colours, owner names and in-game shop interactions correspond to ten unique stores. The accessory shop sign is aligned with the gameplay name.
- Expanded the outdoor pedestrian population to eight regular residents plus the three staged diva rivals. Delivery-job target selection now covers all eight ordinary residents.
- Reduced relationship growth again: first shop conversation gives no points; later conversations grant at most +1 every 10 minutes per shop, and completing a shop job grants +1. Values remain clamped to 0–100.
- Added a circular neighborhood minimap with player direction, district labels (ÇARŞI / MEYDAN / MAHALLE), and an in-game day/time indicator. Added a day/night lighting and ambient/fog transition.
- Added camera obstruction handling using a sphere cast so the follow camera shortens its distance rather than freely clipping through nearby geometry.
- Shop product screen title now reflects the actual shop entered. Frame target is consistently 60 FPS across the two runtime systems.
- Source-level checks were run before committing these edits. They are static checks only: Unity Editor compilation, an Android build, live device gameplay, camera behavior, and touch-layout validation remain unperformed in this environment.

 
## 2026-12-14 — home, sleep, energy, motorbike and city/character pass

- Added a separate original Diva home at the north end of the neighbourhood, with a door, porch, windows, roof, garden details, interior room layout, bed/mattress, bedside furniture and map marker. Home interaction is proximity-based through the existing ETKİLEŞİM control.
- Added sleep choices: an eight-hour sleep restores energy to 100; a two-hour rest restores up to 35 energy. Both advance the saved in-game clock. Walking drains energy over time; at low energy the character moves more slowly. Energy is stored in PlayerPrefs.
- The world clock is now a saved day/minute value used by the daylight and night lighting transition, with validation for non-finite saved time and bounded day count. The HUD reads the same shared clock rather than calculating a second independent clock.
- Added a stylized procedural pink motorbike near the starting area. The player can mount/dismount with ETKİLEŞİM, steer/move with the existing joystick, see km/h while riding, and use a wider camera follow distance. A short post-interaction cooldown avoids immediate remount loops.
- Added upper-storey balconies, railings, flower boxes and street bins; refined the home floor/entry geometry and added shell/face accents to the player and neighbourhood models. Shopkeeper models gained store-specific headwear/accessories and subtle idle motion.
- Corrected the contest standings so the printed nine NPC names are drawn from the actual displayed contestant models instead of a mismatched hard-coded list. Updated the neighbourhood tutorial with the home and motorbike locations.
- Added/updated `UnityProject/Tools/audit_unity_source.py` and `.github/workflows/unity-source-audit.yml`. The latest GitHub Actions run for commit `beddd10f0f6ab9b575eb82f9f34b4d8f3a17a165` passed **26/26** static source checks.
- Static checks do not compile or execute Unity C#. The Unity Editor, Unity Build Automation, Unity Android APK build and physical-device test have not been run here. Home/bed collision layout, the sleep transition, motorcycle mounting/steering, camera framing, touch layout and Android performance still need validation in Unity on a real device.
- Remaining art limitation: characters, house, balconies, shops and motorcycle are still procedural low-poly primitive-based models. They are more detailed than the earliest placeholder pass, but are not complete professionally modelled/rigged assets or imported animation clips. Separate throttle/brake touch controls, vehicle collision/fall behaviour, traffic AI and live Cloudflare sync also remain unfinished.
- This section supersedes earlier status notes in this handoff that said there was no loan, no sleep/home or no vehicle. Earlier five-minute affinity/+2 notes are superseded by the current rule: no first-chat points, at most +1 chat point per ten-minute per-store cooldown, and +1 per completed shop job.
 
## 2026-12-14 — vehicle touch controls and Unity Android build pipeline
- Added separate hold-to-use GAZ and FREN touch buttons. They appear only while mounted; the player steers with the left joystick, holds GAZ to move, and holds FREN to stop. Releasing either touch resets its input, including when the pointer leaves the button.
- Added the vehicle pedal checks to the Unity static source audit.
- Added `.github/workflows/unity-android.yml`, a manual GameCI Unity 6 Android APK workflow targeting the actual `UnityProject/` folder. It requires repository Actions secrets `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD`; successful APKs are uploaded as a workflow artifact.
- This workflow has been authored but has not yet completed a Unity build. Do not use the separate repository-root Godot APK workflow as evidence of a Unity build.
- Remaining tasks that cannot be certified from source alone: run the licensed Unity build; fix any compiler/import/build errors it reveals; test controls, collisions, camera, indoor shop/home transitions and save/load on a physical Android phone; profile and optimize actual device frame time/memory; deploy Cloudflare using account credentials; and replace procedural placeholder meshes with final original rigged art/animation assets.


## 2026-12-14 — main menu, garage, pedestrians and city overview

- Replaced the previous simple title panel with an in-game main menu containing **BAŞLAT**, **MOTOR AL**, **MODİFİYE** and **AYARLAR**. The menu camera uses an angled city overview at an oblique elevation rather than a straight-down map view.
- Added a five-style motorcycle gallery (Scooter, Enduro, Naked, Chopper and Sport) with prices of 300, 650, 950, 1,350 and 1,750 TL. Ownership and selected motorcycle are saved locally.
- Added garage paint changes for 75 TL and three performance upgrade levels with increasing prices. Bike type, ownership, paint and upgrade level are stored in local PlayerPrefs; they are not yet synchronized through Cloudflare.
- Expanded the neighbourhood from eight to twelve regular residents, plus three diva rivals. Each resident receives different colours/accessories and a larger multi-point patrol route; delivery jobs and money requests can target the regular residents.
- Renamed the passerby tip action to **YOLDAN GEÇENE PARA SOR**. It selects a nearby regular pedestrian; the pedestrian may refuse or give 25, 50 or 75 TL. Each pedestrian has a saved one-minute cooldown.
- Streetlight contact now uses a brief cartoon spring-wobble. No realistic high-speed crash, rider injury or pole-toppling simulation is implemented.
- UnityProject/README.md was refreshed to reflect the new menu, garage, 12 residents and limitations.
- The updated static audit passed **43/43 checks** on commit cc7a4a0673315ead1ec12b77f75e4a142bead760; the subsequent visual-generator update also triggered a passing audit on commit b070d675bda4685482a573e91232bc956e0b2564. Static audit results do not establish a Unity C# compile or phone playtest.
- The Blender generator now adds additional face/jewel details and subtle wing/abdomen idle motion. Workflow run 49334002620 has been started to regenerate and commit the FBX. Until Assets/Resources/Characters/DivaRoach.fbx is confirmed on main and checked in Unity, the runtime may still use its procedural character fallback.
- No licensed Unity Android APK build or physical-device gameplay test has been completed. The root Android workflow remains the separate Godot project; the Unity-specific GameCI workflow needs the repository Unity license secrets.


## 2026-12-14 reference-video visual update (latest state)
- The third-person neighborhood reference is `1000293520.mp4`: warm-toned apartment/shop façades, brick-pattern plaza, central fountain, mature leafy trees, benches, rear-view human avatar, circular minimap and motorcycle touch controls. The other two uploaded clips are separate Brawl Stars UI/gameplay references, not the neighborhood scene.
- `DivaWorldBootstrap.cs` now builds an original stylized human player avatar instead of the previous six-legged cockroach player: head/face/hair, dark jacket, trousers, backpack, hands and sneakers. The CharacterController has been resized for the human silhouette.
- New `DivaHumanoidAnimator.cs` adds procedural idle breathing, alternating arm/leg walk and run cycles, and a forward-leaning motorcycle pose. This is transform animation, not a skinned mesh/Animator Controller or motion-capture animation.
- Plaza paving joints are denser and tree canopies now use multiple foliage clusters and branches. Existing shop/apartment façades, balconies, fountain, minimap and ride controls remain.
- Neighbourhood NPCs, shopkeepers and rivals still use the previous insect-style procedural models. They have NOT yet been converted to human models. The FBX pipeline remains intended for NPC assets and is not used for the new player avatar.
- The scene is an original approximation of the reference's overall look and gameplay framing. It does not contain the exact game's copyrighted character, building meshes, textures, logo or UI.
- Static source audit was extended for the humanoid animator and visual updates. This is not a Unity Editor compile or a device test. No Unity APK build or phone playtest has been completed.


## 2026-12-14 — full human character replacement for first playtest
- Replaced the 12 resident and 3 rival insect NPC meshes with original stylized human models: varied skin/hair/clothing palettes, face, hair, ears, eyes, nose, tailored jackets, trousers, hands, sneakers, backpacks and rival accessories. All have articulated arm/leg pivots and use `DivaHumanoidAnimator` for idle/walk motion.
- Rebuilt shopkeepers as human characters with faces, hair, aprons, role-specific headwear/glasses and humanoid idle animation. No visible insect NPC or shopkeeper model is intentionally created by the current `BuildPeople`/`BuildShopkeeper` paths.
- The main player root is named `Diva character` so `DivaGameplaySystems.TryInitialize()` can find it. Player model and NPC models are original stylized procedural 3D assets, not imported high-poly sculpted meshes or skinned motion-capture rigs.
- The city already has ten storefront/apartment façades, windows, balconies, flower boxes, shop signs/awnings, roads, crosswalks, plaza, fountain, trees, benches and lamps; plaza paving and tree canopies were previously enriched. This is a complete procedural first-playtest art pass, not a claim of photorealistic fidelity.
- Source audit was updated to check the new humanoid model pipeline. Static audit does not replace Unity Editor compilation or Android device testing. Before the user tries the game, inspect the latest Unity source audit result and do not call the project device-tested unless an APK is built and launched on a phone.
