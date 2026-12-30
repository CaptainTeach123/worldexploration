import * as THREE from 'three/webgpu';
import { GLTFLoader, type GLTF } from 'three/addons/loaders/GLTFLoader.js';
import { MeshoptDecoder } from 'three/addons/libs/meshopt_decoder.module.js';

/** Loads and caches textures and glTF models. Handles never change identity, so materials can be built before pixels arrive. */
export class Assets {
  private readonly tex = new Map<string, THREE.Texture>();
  private readonly gltf = new Map<string, Promise<GLTF>>();
  private readonly waits: Promise<unknown>[] = [];
  private done = 0;
  onProgress: (done: number, total: number) => void = () => {};
  constructor(private readonly base: string, private readonly anisotropy = 8, private readonly maxSize = 4096) {}
  /** Shrinks an image that is larger than this device should hold. */
  private async fit(img: HTMLImageElement): Promise<HTMLImageElement | HTMLCanvasElement> {
    const k = this.maxSize / Math.max(img.width, img.height); if (k >= 1) return img;
    const c = document.createElement('canvas'); c.width = Math.round(img.width * k); c.height = Math.round(img.height * k);
    const x = c.getContext('2d'); if (!x) return img;
    x.imageSmoothingQuality = 'high'; x.drawImage(img, 0, 0, c.width, c.height); return c;
  }

  private track<T>(p: Promise<T>): Promise<T> { const q = p.finally(() => { this.done++; this.onProgress(this.done, this.waits.length); }); this.waits.push(q.catch(() => {})); return q; }
  texture(path: string, srgb: boolean): THREE.Texture {
    const hit = this.tex.get(path);
    if (hit) return hit;
    const t = new THREE.Texture();
    t.wrapS = t.wrapT = THREE.RepeatWrapping; t.anisotropy = this.anisotropy;
    if (srgb) t.colorSpace = THREE.SRGBColorSpace;
    this.tex.set(path, t);
    void this.track(new THREE.ImageLoader().loadAsync(this.base + path).then((img) => this.fit(img)).then((img) => { t.image = img; t.needsUpdate = true; }));
    return t;
  }
  model(path: string): Promise<GLTF> {
    let g = this.gltf.get(path);
    if (!g) { const l = new GLTFLoader(); l.setMeshoptDecoder(MeshoptDecoder); this.gltf.set(path, (g = this.track(l.loadAsync(this.base + path)))); }
    return g;
  }
  async ready(): Promise<void> { let n = -1; while (n !== this.waits.length) { n = this.waits.length; await Promise.all(this.waits); } }
}
