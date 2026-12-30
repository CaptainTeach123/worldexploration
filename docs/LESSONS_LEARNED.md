# Lessons learned

- **Built-in camera nodes in a post pass describe the full-screen quad,** not the scene camera. The airlight glow appeared in the wrong place until the scene camera was bound with `uniform(camera.position)` and similar.
- **Do not reassign a variable that a TSL `Fn` closes over.** The node then refers to itself, and compiles to "Recursion detected".
- **Normal maps need a `uv` attribute** even when sampling by world position, because tangents come from its derivatives. Without it, lamps stopped lighting the ground.
- **`addAssign` works only inside `Fn`.** In plain material code it logs "No stack defined" and silently does nothing. Build a new node instead.
- **`normalMap` scales everything you give it.** Mix added relief in after scaling, or flattening a puddle also flattens its ripples.
- **One bad pixel becomes a glowing ball.** On WebGPU a forest material gives a non-finite value at a rare pixel, and bloom spreads it. The scene colour is therefore limited before any post pass. Comparisons with `step` do not detect NaN reliably, so clamp and compare pictures instead.
- **Capture WebGPU frames with `toBlob` straight after `render()`.** `drawImage` from the canvas is black in headless Chromium. Capture before `__compose` returns, because it removes its actors.
- **Every wait during the start needs an end.** An unanswered IndexedDB request, or an `AudioContext` that throws, left players on "Opening the gate…" for ever. Storage now gives up after 2 s, sound is optional, and faults are shown on screen. Test the start with broken storage and sound, not only with a healthy browser.
- **Exponential fog integrals divide by the ray's slope.** Keep the slope away from zero or a line appears at the horizon.
- **Rough surfaces turned white at a distance** because three reflects ambient light at grazing angles without occlusion. Isolate lights one at a time to find such things, rather than guessing.
- **A wrong threshold can look like a style.** Puddles covered nearly all paving for days of work, and read as "pale stone". Three fixes treated the symptom. Giving puddles a true reflection made the mistake obvious. When a surface looks wrong, draw its masks.
- **Bounds of compressed skinned meshes are not in metres.** Scale characters by joint positions.
- **Generated models arrive with a million triangles or more.** Remesh before rigging.
- **A passing test suite hid an empty game.** Every creature test passed while real expeditions met nothing at night, because a steady walker had left every territory by then. `tools/soak.ts` found it in 8 seconds. Simulate the whole experience, not only its parts.
- **Balance runs both ways.** The first fix made camping deadlier than walking, because a full pack of wood could not last a night.
- **Test helpers that start late in the day skip phases.** Set the clock explicitly.
