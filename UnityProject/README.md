# Keko Simülatör — Unity Mobile Project

Unity 6 project targeting Android in landscape orientation.

## Implemented in source
- Original neighbourhood scene with roads, plaza, fountain, benches, trees and ten storefronts.
- Stylized Turkish keko player and residents: close-cropped hair, caps, cheek marks, dark crew outfits and a separate red rival group.
- Mobile joystick, camera orbit, interaction controls and motorcycle throttle/brake.
- Five motorcycle types, garage purchases, paint/performance upgrades, wheelie and tucked riding pose; tucked riding increases speed.
- Mechanic shop checkpoint race with timed rewards.
- Clothing shop with five tops, five trousers, five shoe styles, five headwear styles and three glasses.
- Paid poor-house ownership, persistent furniture purchases, bed sleep and fountain-side bench rest.
- Hunger, thirst, food/water consumption, fountain hydration and energy.
- Ten shop jobs, recurring wealthy-uncle spare-part collection missions, wallet, day/night clock and local/cloud save code.

## Verification status
The GitHub Unity source audit checks source structure and expected feature hooks. It is not a Unity Editor compile, Android APK build, or physical-device playtest. The Unity Android workflow requires the repository Actions secrets UNITY_LICENSE, UNITY_EMAIL, and UNITY_PASSWORD and must be manually dispatched. Do not treat the separate root Android workflow as a Unity APK; that workflow builds the repository's Godot project.
