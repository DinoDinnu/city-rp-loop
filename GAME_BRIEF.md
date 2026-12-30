NAME: Mobile RP

CORE HOOK (the reason to play this instead of other games)
- A big, living, GTA-RP-style city for people on cheap Android phones. It runs fully OFFLINE, installs small, and works in short sessions. The pitch: "a whole city life in your pocket, no internet, no big download."
- Original Indian-style city (autos, chai stalls, markets, flyovers, local shops, festivals, cricket). Multiple languages for UI and NPC lines (English, Hindi, Telugu first). Never use GTA or Free Fire names, characters, logos, maps, music or assets.
- NPCs remember what you do and react in funny, dramatic ways, so every session makes a story worth sharing.

TARGET DEVICE
- Cheap Android phones (2-4 GB RAM). 30 FPS target. Quality presets: Low (default), Medium. Base download under 200 MB; large assets in Play Asset Delivery packs. Prefer the smaller option when quality is similar and log size impact of every change.

THE CITY
- Large map with districts (downtown, residential, bazaar/market, industrial docks, beach, highway ring, outskirts). Real road network, traffic lights, sidewalks, crossings, alleys.
- Chunk streaming like Minecraft: additive scenes + Addressables, async, configurable radius, low-detail far skyline, memory within 1.5 GB.
- Interiors as small separate scenes. Day/night and weather.
- Procedural map tool so the city is generated and adjusted by code.

GRAPHICS
- Detail only where the player looks (nearby streets, player vehicle, NPC faces in talk, shop fronts). Low-poly, low-res textures, atlases, instancing, LOD, occlusion culling, fog to hide pop-in, URP mobile profile, ASTC compression.

NPC BRAINS
- Full simulation only near the player (max 30 at once); far NPCs use cheap schedule simulation.
- Each NPC: name, age, job, home, workplace, personality, needs (hunger, energy, money, social), mood, daily schedule, short-term memory, relationship value toward the player.
- Utility-AI decisions + behavior trees. Actions: walk, sit, work, shop, talk, eat, drive, flee, call police, fight, complain, laugh, gossip.
- Pooling, staggered AI updates.

NPC VOICE AND REACTIONS
- NPCs speak short casual lines when something happens: player bumps or pushes them, hits them, drives close, honks, steals, helps them, greets them, or ignores them. Lines depend on personality, mood, relationship and language.
- Each NPC has a voice profile (pitch, speed, tone, style) so different NPCs sound different. Use a small bank of original voice clips with pitch/speed variation, or Android text-to-speech, whichever keeps size smallest. Verify choice with the docs and log the size impact.
- Content setting: "Casual" (default, mild everyday banter, no slurs or hate, no sexual content) and "Family-friendly" (cleaner lines). Never include slurs, hate speech or content that would break Google Play policy. All lines and voices must be original or properly licensed. Never clone a real person's voice.
- Player voice option: pick the player character's voice (pitch/type) for greetings and reactions.
- Voice options screen: change NPC voice style globally (original, deep, light, fast, slow) and toggle NPC speech on/off, subtitles on/off, subtitle size, per-language voice.

AUDIO SETTINGS
- Separate sliders: master, music, effects, NPC voices, vehicle/engine, ambient city, UI sounds. Mute toggles. Mono/stereo. "Battery saver audio" that reduces voice count. Save settings.

CUSTOM HUD
- HUD editor: drag, resize and rotate buttons; change opacity; choose layouts (Classic, Minimal, Left-hand, Right-hand, Large buttons); toggle minimap, health, hunger, energy, money, wanted level; reset to default; save up to 3 presets.
- Controls: sensitivity sliders, camera distance, tilt/steering style for vehicles, auto-run, aim assist-like helpers where needed.
- Accessibility: text size, color-blind friendly options, haptics on/off.

RECORDING AND SHARING
- A clip feature: one button to record the last N seconds or start/stop recording gameplay, saved to the phone gallery in a small vertical-friendly format. Options: quality, duration, include/exclude mic and game audio, optional watermark with the game name. Ask permissions only when used. Research the correct Android screen-capture approach, pick the lightest one, and log battery/size/performance cost.
- Share button to send clips to Instagram, YouTube Shorts, WhatsApp via the Android share sheet.
- Photo mode: hide HUD, free camera, filters, save/share screenshot.
- Auto "highlight" markers: when a big event happens (chase, crash, funny NPC reaction), offer "Save clip?" at a calm moment, never mid-action.

GHOST PLAYERS (offline-friendly, no servers)
- Players can export a small "city profile" code or file (job, home, reputation, outfit). Friends can import it so that character appears as an NPC in their city. Friend codes to share. No live servers.

LIVE EVENTS
- Seasonal events tied to real festivals and sports seasons (such as Diwali, cricket season), delivered as small downloadable content packs, with an offline fallback.

PLAYER SYSTEMS (priority order)
 1. Movement, camera, touch controls, vehicle enter/exit.
 2. Chunk streaming city + procedural map.
 3. Settings menu: audio, HUD editor, controls, language, graphics, content setting.
 4. Character creation (name, look, backstory, voice).
 5. Vehicles with traffic and lights.
 6. NPC citizens with brains, schedules and memory.
 7. NPC speech and reactions + voice profiles + subtitles.
 8. Jobs: taxi, mechanic, delivery, shopkeeper, paramedic, police, as roleplay loops.
 9. Home: apartment, money, hunger, energy, health.
10. Crime and consequences: wanted level, police, fines, jail/hospital, reputation.
11. Relationships and memory.
12. Clip recording, photo mode, share.
13. Ghost player import/export.
14. Save/load.
15. Ads and "Vote for multiplayer" counter button.
16. Festival event pack system.

MONETISATION AND PLAY STORE RULES
- Free to play with image-only AdMob ads, no video ads. Every ad has a visible X from the first frame. Show ads only at calm moments (game open, between jobs, after score screens), never during gameplay. Max one per session by default. Pause the game while an ad shows. Follow Google Play policy; build an Android App Bundle.

LATER (do NOT build now)
- Real-time multiplayer with voice and text chat, only if the vote counter reaches 5,000.

REALITY RULES
- Build vertically: a small playable slice first (one district, 10 NPCs with speech, one job, one car, settings menu, clip button), prove it on a low-end phone, then expand.
- Every task has an acceptance test (build passes, test passes, screenshot checked, frame time, memory and APK size logged). Never add a feature that fails the size or performance limits; simplify it and log why.
