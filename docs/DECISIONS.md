# Decisions

1. **WebGPURenderer with TSL.** One shader source for WebGPU and WebGL2. A spike confirmed both backends before any material was written. Choosing the older WebGLRenderer would have meant rewriting every shader later.
2. **Solo play runs the real server.** Slightly more work per frame, but one code path, and every solo session tests the multiplayer rules.
3. **Rapier for players, 2D obstacles for creatures.** Players need slopes, steps and prediction. Creatures need thousands of cheap queries and path-finding.
4. **Analytic terrain.** Server and client agree on the ground without shipping heightmaps. The cost is that sculpting means editing a function.
5. **JSON on the wire for now.** At 189 kbit/s per client it is readable and affordable. Revisit when entity counts grow.
6. **SQLite through `node:sqlite`.** No native dependency. Needs Node 22.13 or newer, and still prints an experimental warning.
7. **Closed-form fog and airlight instead of ray marching.** Most of the look for a fraction of the cost, without noise.
8. **Procedural architecture, generated characters.** Code excels at masonry and repetition. Faces, cloth and anatomy needed sculpts.
9. **Four permanent callings.** This replaces the earlier decision against classes, at the owner's request. A calling belongs to the character, so a company has to rely on its members. Hunger wears people down but never kills.
10. **Unity was started and set aside.** The owner asked for a rebuild in Unity, then chose to stay with Three.js. `unity/README.md` keeps the plan. A C# port of the rules and an art export exist only as unfinished local branches.
11. **Isometric camera.** A long lens (26 degrees) at a fixed 42 degree angle, not an orthographic one, so that fog, shadows and reflections need no second version. Only about 40 m around the player is seen, which also makes the game several times cheaper to draw.
12. **Night has one warm colour: fire.** Everything else goes to cold slate under a large moon.
13. **Few, meaningful beasts, and permanent death.** Asked for by the owner. Loot is personal and tied to a calling, so that a company never argues over it. Gear lasts until its owner dies, and so does the character.
14. **The rebuild in Unity is on again, for Windows PC only.** The owner decided this because the browser version lagged on a PC with an RTX 3080. The browser version is frozen as it stands. The C# rules and the exported art, made during the first attempt, are the starting point.
15. **A day lasts 12 minutes in the Unity version.** Asked for by the owner, together with much more detail. The journey now spans about three nights. The browser version keeps its 45 minutes.
16. **The C# rules lead.** Beasts, trophies, death and the exchange of blows are finished only there. The browser version stays the reference for movement, trade, cooking, the town and the world, and recordings still compare those bit for bit.
17. **A dead character leaves a tombstone, not nothing.** Deleting the save would let its token begin again unnoticed, and the client could not be told how it ended.
18. **Length-prefixed JSON over TCP for up to four PCs.** One reliable stream is simple, and a snapshot that still waits is replaced by the next. Unreliable UDP would hide lost packets better, at the cost of a second protocol.
19. **Unity's world is dressed, not edited.** The mourning city is a layer of placements over the frozen browser world, so that recordings of the browser game still test the rules. The server knows every solid of it.
20. **HDRP shaders are copies of Lit with a few calls added.** A script makes them from the installed package. Shader Graph files written by hand would break silently, and Lit alone cannot read vertex colours, weather or the cutaway.
21. **The build in the Unity editor goes on without what the game can spare.** Characters, sounds and effects have plain stand-ins, so a step that fails there is reported and skipped. Nobody could try the first opening beforehand, and a playable world with a capsule in it tells more than an error alone.
22. **Lengths of time are relations.** Oil, wood, hunger, weather and hunts are derived from the day in one place (`Pace`), so that another length of day needs one edit. What belongs to a fight stays in seconds.
23. **The old town lives in the tests.** The new one draws its own random numbers and has more people, so the recordings of the browser version play with a copy of the old townsfolk instead of being thrown away.
24. **Small animals are played on each client from a seed of the server.** They matter to nobody's safety, and sending them would cost more than everything else in the world together.
25. **The exposure of the Unity version is written, not measured.** Light and exposure lie on one curve through the day. Automatic exposure would pump with every lantern, and a night would never look darker than a day.
26. **Detail follows from people, not from chance.** Each house has one household, and each thing draws the company that suits it. Scenes made by hand come first and rules fill in around them.
27. **Solids follow what is seen.** In the played world of the Unity version each prop has solids that were fitted to its mesh, and the land under two buildings is levelled. The bare world of the recordings keeps the old ones.
28. **Houses open as a plan.** From above, a house on the near side of a street hides the street. A tube round the player left scraps in the air, so such houses are cut level at the hip of the player.
29. **The map is drawn by the game and turns with the view.** Players could not find their way out of the city. The map is made from the placements of the world each time, so it can never disagree with them. Up on it is up on the screen, because it is read in order to walk. Only what the company came near is drawn, so that guidance does not give away the wood. The recorded expedition keeps its stages without a target, and the client works those out.
