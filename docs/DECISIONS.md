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
10. **Rebuild for Windows PC in Unity.** The owner chose this after playing the browser version, and it overrides the original brief's ban on Unity. The browser version stays playable and is the reference for behaviour. The rebuild lives in `unity/`, uses HDRP and keeps the authoritative server design.
