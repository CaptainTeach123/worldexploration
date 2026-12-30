# Rendering

`WebGPURenderer` with TSL node materials: WebGPU where available and WebGL2 elsewhere, from one shader source.

**Frame:** shadow map, scene pass (4x MSAA on high), GTAO, volumetric mist, airlight, light shafts, bloom, AgX tone mapping with a restrained grade, FXAA.

- **Materials** (`materials.ts`): macro variation, moss on ledges, rain darkening, puddles that flatten normals. `MatteStandardMaterial` limits the grazing reflection of rough surfaces.
- **Terrain** blends grass, litter, mud, paving and rock by painted weights and slope.
- **Haze** is a closed-form integral of exponential height fog. It takes the colour of the sky behind each pixel, so distant hills sink into the right part of the horizon.
- **Mist** is volumetric on medium and above (`volumetric` in `nocturneRenderer.ts`). It is marched at half resolution through a slab above the ground, 9 to 24 steps, then blended back with regard to depth. The four strongest nearby lights glow inside it, gaps in the canopy stand in it as shafts, and rain crosses it in sheets. Low paints mist on surfaces instead.
- **Airlight** (`nocturneRenderer.ts`) integrates light scattered towards the eye around every active lamp in closed form. It gives volumetric glow at the cost of one full-screen pass.
- **Cloud shadows and canopy dapples** are part of the sun's own colour node, so every material receives them.
- **Clouds** are lit by comparing density towards the light. Sheet lightning brightens them from inside.
- **Sky occlusion** on the ground is baked for each vertex by the geometry workers from walls, trunks and crowns.
- **Parallax** gives road setts real depth on high and ultra. `cobble_h_c.webp` holds the heights.
- **Lights:** `LightPool` maps hundreds of flames onto 4 to 12 real point lights. The count never changes, so shaders never recompile. Distant lamps are billboards that pierce the fog.
- **Sun and moon** share one directional light. High uses two shadow cascades and ultra three. Lower presets use a single snapped map.
- **Light shafts** smear open sky outward from the sun or moon in screen space.
- **Weather** (see `Stage` and `Atmosphere`):
  - Rain: lit streaks, splashes, ripple rings in standing water, rivulets on walls, soaked characters.
  - Storm: forked bolts placed in the world, with thunder delayed by their real distance.
  - Snow: always lies above `env.snowLine` (104 m), and rain turns to snow as the road climbs past 84 m.
  - Wind: gust fronts cross the land and bend trees and grass in waves.
  - Forest: falling leaves by day, fireflies from dusk.
- **Sunbeams** in churches are prisms whose far ends the shader pushes along the light.
- **Puddles** reflect the sky analytically. Lamps appear in them as highlights.
- **Buildings** have a fine and a coarse mesh, chosen for each chunk by distance (`buildingDetail`).
- **Smoke and crows** are animated on the GPU. Crows leave before dusk, as a warning.
- **Exposure** follows the time of day and whether you are indoors. It is scripted, not measured from the image.
- **Flora:** instanced prototypes at two levels of detail, re-bucketed as the camera moves.

Quality switches that change shader code live in `features` in `env.ts`, and must be set before the first material is built.

**Overhead view.** `view/overhead.ts` places the camera and sets `env.over`, `env.clear` (air that fog ignores) and `env.centre` (middle of the rain and snow). `cutaway()` in `materials.ts` opens whatever hides the player, and lifts church roofs through `env.indoor`. Ask for the opening version of a material with `lib.get(name, true)`. Set `MeshBuilder.whole` for things that must stay in one piece, such as street lamps. `env.sight` is how far the player sees before the dark closes in. Test with `--iso` and the `iso_*` shots.

**Look.** The grade drains colour from everything but fire and blood, and adds film grain. Ambient light is an analytic sky with occlusion baked per vertex (`skylight.ts`, `openSky.ts`). High and ultra add relief marching on paving, contact shadows, screen reflections in wet ground, and SMAA. Low has none of these.

Not implemented: reflection probes, occlusion culling and GPU-compressed textures. See `ROADMAP.md`.
