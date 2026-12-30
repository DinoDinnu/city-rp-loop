NAME: [your original game name]
GENRE: Single-player open-world "roleplay life" game for Android (Unity, C#), inspired by the GTA RP experience: you are a citizen of a living city with a job, home, money, relationships, crime and consequences. Original game only.

THE CITY (map)
- A large GTA-style city with districts: downtown with tall buildings, residential suburbs, industrial docks, beach/boardwalk, highway ring, hills/countryside, an airport edge.
- Real road network: highways, main roads, side streets, intersections with traffic lights, sidewalks, crossings, alleys, parking lots.
- Interiors for key places (apartment, shops, garage, police station, hospital, bar, job sites) as small separate scenes.
- Day/night cycle and simple weather (clear, rain, fog).
- WORLD STREAMING: the city is split into a grid of chunks like Minecraft. Only chunks near the player are loaded; far chunks unload. Use additive scenes with Addressables, async loading with no frame spikes, a configurable radius, and a low-detail far view of the skyline. Memory target: within 1.5 GB total on a 4 GB phone.
- Generate the map with a procedural tool script (roads, blocks, building placement from a seed) so it can be built and adjusted by code.

GRAPHICS (detail only where the player looks)
- High detail: the area around the player, the player's vehicle, faces and hands of NPCs in conversation, shop fronts and signs on the current street.
- Everything else: low-poly, low-resolution textures, simple materials, baked lighting, texture atlases, GPU instancing, aggressive LOD groups, occlusion culling, short draw distance with fog to hide pop-in.
- Unity URP with a mobile profile. Quality settings: Low (default) and Medium. Target 30 FPS on cheap Android phones.
- Compress textures (ASTC), audio and meshes. Report the size effect of each asset change.
- Base download under 200 MB; large assets in Play Asset Delivery packs. When quality is similar, always choose the smaller option.

PEOPLE AND NPC BRAINS
- Hundreds of ambient citizens, but only simulated in full near the player. Far NPCs use a cheap abstract simulation (position on a schedule, no animation). When the player approaches they appear in a believable place and state.
- Each NPC has: name, age, job, home, workplace, personality traits, needs (hunger, energy, money, social), mood, and a daily schedule (sleep, commute, work, eat, leisure).
- Brain: utility-AI / needs-based decision system plus simple behavior trees. Actions: walk, sit, work, shop, talk, eat, drive, flee, call police, fight. Each NPC picks the highest-scoring action based on needs, time of day and the situation.
- Navigation: Unity NavMesh for walking; waypoint lanes for traffic.
- Reactions: NPCs notice the player, react to crimes (flee, report, fight back), keep short-term memory of events, and hold a relationship value for the player that changes dialogue and prices.
- Dialogue: written dialogue trees that vary by personality and mood. No online AI during gameplay.
- Performance: full AI for at most 30 NPCs at once, object pooling, AI updates staggered across frames.

PLAYER SYSTEMS (priority order)
 1. Movement, camera, touch controls, sprint, jump, enter/exit vehicle.
 2. Chunk streaming for the city.
 3. Character creation: name, look, backstory.
 4. Vehicles: driving with simple physics, fuel, traffic that obeys lights.
 5. Jobs: taxi, mechanic, delivery, shop worker, paramedic, police, with tasks and pay, built as RP loops.
 6. Home: apartment (rent, sleep, save), money, hunger, energy, health.
 7. NPC citizens with the brains above.
 8. Crime and consequences: wanted level, police response, fines, jail or hospital, reputation.
 9. Relationships: NPCs remember you; friends, enemies, business contacts.
10. Save/load of world state, inventory and relationships.
11. Menu with a "Vote for multiplayer" button (counter only).

ROLEPLAY FEEL
- No mission list to finish. The city runs on its own and the player chooses a life: honest worker, racer, small-time criminal, etc.
- Random events: accidents, robberies, job offers, NPC requests.
- Choices have lasting effects on money, reputation and NPC behavior.

MONETISATION AND PLAY STORE RULES
- Free to play, image-only ads via Google AdMob, no video ads.
- Every ad has a visible close button (X) from the first frame. Show ads only at calm moments (game open, between jobs, after a score screen), never during gameplay. Max one per session by default. Pause the game while an ad is on screen.
- Follow Google Play policy; build as an Android App Bundle; no copied IP.

LATER (do NOT build now)
- Multiplayer with voice and text chat, only if the vote counter reaches 5,000.

REALITY RULES
- This is a very large game. Build vertically: first a small playable slice (one district, 10 NPCs, one job, one car), proven on a low-end phone, then expand district by district.
- Never add a feature that fails the size or performance limits. If it does not fit, simplify it and log why.
- Every task needs an acceptance test (build passes, test passes, screenshot checked, frame time and memory logged).
