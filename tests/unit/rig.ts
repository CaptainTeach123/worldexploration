import { readFileSync } from 'node:fs';
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { MeshoptDecoder } from 'meshoptimizer';
import * as THREE from 'three/webgpu';
import { MotionLibrary, type MotionFile } from '@nocturne/engine/animation/motion';
import { STYLES } from '../../apps/client/src/characters/cast';
import { Humanoid } from '../../apps/client/src/characters/humanoid';

export const motionFile = JSON.parse(readFileSync('assets/models/motion.json', 'utf8')) as MotionFile;
export const library = new MotionLibrary(motionFile);
/** The skeleton of a character without its skin, which needs no browser. */
export async function skeleton(model: string): Promise<THREE.Object3D> {
  await MeshoptDecoder.ready; const d = await new NodeIO().registerExtensions(ALL_EXTENSIONS).registerDependencies({ 'meshopt.decoder': MeshoptDecoder }).read(`assets/models/${model}.glb`), root = new THREE.Object3D();
  type N = ReturnType<ReturnType<typeof d.getRoot>['listNodes']>[number];
  const go = (n: N, to: THREE.Object3D): void => { const o = new THREE.Object3D(); o.name = n.getName(); o.position.fromArray(n.getTranslation()); o.quaternion.fromArray(n.getRotation()); o.scale.fromArray(n.getScale()); to.add(o); n.listChildren().forEach((c) => go(c, o)); };
  d.getRoot().listScenes()[0].listChildren().forEach((c) => go(c, root));
  return root;
}
export async function humanoid(model: keyof typeof STYLES, seed = 0.3): Promise<Humanoid> { return new Humanoid(await skeleton(model), STYLES[model], library, () => new THREE.Group(), seed); }
/** World position of a joint as drawn. */
export const at = (h: Humanoid, joint: string): THREE.Vector3 => new THREE.Vector3().setFromMatrixPosition(h.rig.bones[h.rig.index[joint]].matrixWorld);
