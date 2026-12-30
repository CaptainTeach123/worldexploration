# Rendering

`WebGPURenderer` with TSL node materials: WebGPU where available and WebGL2 elsewhere, from one shader source.

**Frame:** shadow map, scene pass (4x MSAA on high), GTAO, airlight, light shafts, bloom, AgX tone mapping with a restrained grade, FXAA.

- **Materials** (`materials.ts`): macro variation, moss on ledges, rain darkening, puddles that flatten normals. `MatteStandardMaterial` limits the grazing reflection of rough surfaces.
- **Terrain** blends grass, litter, mud, paving and rock by painted weights and slope.
- **Fog** is a closed-form integral of exponential height fog, plus drifting ground mist. No ray marching.
- **Airlight** (`nocturneRenderer.ts`) integrates light scattered towards the eye around every active lamp in closed form. It gives volumetric glow at the cost of one full-screen pass.
- **Lights:** `LightPool` maps hundreds of flames onto 4 to 12 real point lights. The count never changes, so shaders never recompile. Distant lamps are billboards that pierce the fog.
- **Sun and moon** share one directional light. High uses two shadow cascades and ultra three. Lower presets use a single snapped map.
- **Light shafts** smear open sky outward from the sun or moon in screen space.
- **Puddles** reflect the sky analytically. Lamps appear in them as highlights.
- **Buildings** have a fine and a coarse mesh, chosen for each chunk by distance (`buildingDetail`).
- **Smoke and crows** are animated on the GPU. Crows leave before dusk, as a warning.
- **Exposure** follows the time of day and whether you are indoors. It is scripted, not measured from the image.
- **Flora:** instanced prototypes at two levels of detail, re-bucketed as the camera moves.

Not implemented: reflection probes, image-based lighting, screen-space reflections, occlusion culling and GPU-compressed textures. See `ROADMAP.md`.
