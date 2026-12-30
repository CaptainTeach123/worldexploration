import * as THREE from 'three/webgpu';
import { env } from '@nocturne/engine/renderer/env';
import { clamp } from '@tln/shared/math';

/** Angle above the horizon. A long lens from far away gives the flat, map-like look of an isometric game while keeping true depth for fog and shadows. */
const PITCH = 0.74, FOV = 26;
export const ZOOM = { near: 11, far: 27, start: 16.5 };

/** Looks down on `focus` from a fixed height. `yaw` is the ground direction that points up the screen. */
export function placeOverhead(c: THREE.PerspectiveCamera, focus: THREE.Vector3, yaw: number, zoom: number, shake = 0): void {
  // Upright phones see a narrow slice, so step back until the street fits.
  const D = zoom * clamp(1.15 / c.aspect, 1, 1.7), k = Math.cos(PITCH) * D;
  c.position.set(focus.x - Math.sin(yaw) * k + (Math.random() - 0.5) * shake, focus.y + 1 + Math.sin(PITCH) * D, focus.z - Math.cos(yaw) * k + (Math.random() - 0.5) * shake);
  if (c.fov !== FOV || c.near !== 3) { c.fov = FOV; c.near = 3; c.far = 700; }
  c.updateProjectionMatrix(); c.lookAt(focus.x, focus.y + 1, focus.z); c.updateMatrixWorld(true);
  env.over.value = 1; env.clear.value = Math.max(0, D - 12); (env.centre.value as THREE.Vector3).set(focus.x, focus.y + 5, focus.z);
}
/** Back to a camera at eye level, as on the title screen. */
export function leaveOverhead(c: THREE.PerspectiveCamera): void { env.over.value = 0; env.clear.value = 0; c.near = 0.12; c.far = 2400; c.updateProjectionMatrix(); }

const ray = new THREE.Raycaster(), ndc = new THREE.Vector2(), plane = new THREE.Plane(new THREE.Vector3(0, 1, 0)), hit = new THREE.Vector3();
/** Where the pointer meets the ground at height `y`. `x` and `sy` run from -1 to 1 across the screen. */
export function groundUnder(c: THREE.Camera, x: number, sy: number, y: number): THREE.Vector3 | null {
  ray.setFromCamera(ndc.set(x, sy), c); plane.constant = -y; return ray.ray.intersectPlane(plane, hit);
}
