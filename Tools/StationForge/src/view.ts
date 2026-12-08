import {
  AmbientLight, Box3, BoxGeometry, Color, ConeGeometry, DirectionalLight, EdgesGeometry, Group, HemisphereLight,
  LineBasicMaterial, LineSegments, Mesh, MeshStandardMaterial, OctahedronGeometry, PerspectiveCamera,
  Raycaster, Scene, Sphere, Vector2, Vector3, WebGLRenderer, type Material, type Object3D,
} from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { openSockets, type Placed } from './core/layout';
import { toThreeMatrix, toThreeVec } from './core/snap';
import type { Catalog, Layout } from './core/types';

export interface MeshEntry { obj: Object3D | null; scale: number; warnings: string[]; tris: number }
export type Pick =
  | { kind: 'node'; id: string }
  | { kind: 'socket'; nodeId: string; socket: string; x: number; y: number }
  | null;

const HULL = new MeshStandardMaterial({ color: 0x70767f, roughness: 0.75, metalness: 0.25, flatShading: true });
const TRIM = new MeshStandardMaterial({ color: 0xa4aab5, roughness: 0.6, metalness: 0.3, flatShading: true });
const CAT_COLOR: Record<string, number> = { core: 0x6f86b8, connector: 0x8a8f99, dock: 0xb89a5a, utility: 0x6aa58a };

export function skinMaterials(obj: Object3D): void {
  obj.traverse((o) => {
    const m = o as Mesh;
    if (!m.isMesh) return;
    const pick = (x: Material) => (/trim/i.test(x.name) ? TRIM : HULL);
    m.material = Array.isArray(m.material) ? m.material.map(pick) : pick(m.material);
  });
}

function lights(scene: Scene): void {
  scene.add(new HemisphereLight(0xcfd8ff, 0x20242e, 1.1), new AmbientLight(0xffffff, 0.35));
  const d = new DirectionalLight(0xffffff, 2.2);
  d.position.set(300, 500, 400);
  scene.add(d);
}

/** Visual for one layout. Geometry stays in FBX space; only the matrix carries the placement. */
export function buildGroup(
  _cat: Catalog, layout: Layout, placed: Map<string, Placed>, meshes: Map<string, MeshEntry>,
  opts: { sockets: boolean; selected?: string | null },
): Group {
  const g = new Group();
  for (const [id, p] of placed) {
    const holder = new Group();
    holder.matrixAutoUpdate = false;
    holder.matrix.copy(toThreeMatrix(p.world));
    const me = meshes.get(p.node.part);
    if (me?.obj) {
      const c = me.obj.clone(true);
      c.scale.setScalar(me.scale);
      holder.add(c);
    } else {
      const geo = new BoxGeometry(...p.part.size);
      const box = new Mesh(geo, new MeshStandardMaterial({ color: CAT_COLOR[p.part.category], transparent: true, opacity: 0.45, roughness: 1 }));
      box.position.copy(toThreeVec(p.part.center));
      box.add(new LineSegments(new EdgesGeometry(geo), new LineBasicMaterial({ color: 0xe8c765 })));
      holder.add(box);
    }
    holder.traverse((o) => { o.userData.nodeId = id; });
    g.add(holder);
    if (id === opts.selected) {
      const h = new Group();
      const bb = new Box3().setFromObject(holder);
      const edge = new LineSegments(new EdgesGeometry(new BoxGeometry(...bb.getSize(new Vector3()).toArray())), new LineBasicMaterial({ color: 0xffe066 }));
      edge.position.copy(bb.getCenter(new Vector3()));
      h.add(edge);
      g.add(h);
    }
  }
  if (opts.sockets) {
    const cone = new ConeGeometry(2.4, 7, 8);
    const open = new MeshStandardMaterial({ color: 0x4cd07d, emissive: 0x1d6a3a });
    for (const o of openSockets(layout, placed)) {
      const p = placed.get(o.nodeId)!;
      const m = new Mesh(cone, open);
      const pos = toThreeVec(o.socket.pos).applyMatrix4(toThreeMatrix(p.world));
      const n = toThreeVec(o.socket.normal).transformDirection(toThreeMatrix(p.world));
      m.position.copy(pos).addScaledVector(n, 3.5);
      m.quaternion.setFromUnitVectors(new Vector3(0, 1, 0), n);
      m.userData = { socket: o.socket.name, nodeId: o.nodeId, isSocket: true };
      g.add(m);
    }
    const dia = new OctahedronGeometry(2.2);
    const yellow = new MeshStandardMaterial({ color: 0xe8c765, emissive: 0x6a5a1d });
    for (const [, p] of placed) for (const a of p.part.anchors) {
      const m = new Mesh(dia, yellow);
      m.position.copy(toThreeVec(a.pos).applyMatrix4(toThreeMatrix(p.world)));
      g.add(m);
    }
  }
  g.updateMatrixWorld(true); // manual matrices: without this fit() measures before the parts are placed
  return g;
}

export class View {
  readonly renderer: WebGLRenderer;
  readonly scene = new Scene();
  readonly camera = new PerspectiveCamera(45, 1, 1, 20000);
  readonly controls: OrbitControls;
  private content: Group | null = null;
  private bounds = new Sphere(new Vector3(), 100);
  onPick: (p: Pick) => void = () => {};
  private thumb: WebGLRenderer | null = null;

  constructor(private host: HTMLElement) {
    this.renderer = new WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
    this.renderer.setPixelRatio(window.devicePixelRatio);
    host.prepend(this.renderer.domElement);
    this.scene.background = new Color(0x0b0d12);
    lights(this.scene);
    this.camera.position.set(250, 180, 250);
    this.controls = new OrbitControls(this.camera, this.renderer.domElement);
    this.controls.enableDamping = true;
    new ResizeObserver(() => this.resize()).observe(host);
    this.resize();

    let down: Vector2 | null = null;
    const el = this.renderer.domElement;
    el.addEventListener('pointerdown', (e) => { down = new Vector2(e.clientX, e.clientY); });
    el.addEventListener('pointerup', (e) => {
      if (!down || down.distanceTo(new Vector2(e.clientX, e.clientY)) > 4) return;
      this.pick(e);
    });
    const loop = () => { this.controls.update(); this.renderer.render(this.scene, this.camera); requestAnimationFrame(loop); };
    loop();
  }

  private resize(): void {
    const w = this.host.clientWidth, h = this.host.clientHeight;
    if (!w || !h) return;
    this.renderer.setSize(w, h, false);
    this.camera.aspect = w / h;
    this.camera.updateProjectionMatrix();
  }

  private pick(e: PointerEvent): void {
    if (!this.content) return;
    const r = this.renderer.domElement.getBoundingClientRect();
    const ndc = new Vector2(((e.clientX - r.left) / r.width) * 2 - 1, -((e.clientY - r.top) / r.height) * 2 + 1);
    const rc = new Raycaster();
    rc.setFromCamera(ndc, this.camera);
    for (const hit of rc.intersectObject(this.content, true)) {
      let o: Object3D | null = hit.object;
      if (o.userData.isSocket) { this.onPick({ kind: 'socket', nodeId: o.userData.nodeId, socket: o.userData.socket, x: e.clientX, y: e.clientY }); return; }
      while (o && o.userData.nodeId === undefined) o = o.parent;
      if (o) { this.onPick({ kind: 'node', id: o.userData.nodeId }); return; }
    }
    this.onPick(null);
  }

  show(g: Group, fit: boolean): void {
    if (this.content) this.scene.remove(this.content);
    this.content = g;
    this.scene.add(g);
    if (fit) this.fit();
  }

  fit(): void {
    if (!this.content) return;
    const b = new Box3().setFromObject(this.content);
    if (b.isEmpty()) return;
    b.getBoundingSphere(this.bounds);
    this.controls.target.copy(this.bounds.center);
    const d = this.bounds.radius * 3.0;
    this.camera.position.copy(this.bounds.center).add(new Vector3(0.62, 0.5, 0.62).normalize().multiplyScalar(d));
    this.camera.far = d * 10;
    this.camera.updateProjectionMatrix();
  }

  /** Small offscreen render for the variants strip. */
  thumbnail(g: Group, w = 400, h = 224, dir: [number, number, number] = [0.62, 0.5, 0.62]): string {
    this.thumb ??= new WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
    const t = this.thumb;
    t.setSize(w, h, false);
    const s = new Scene();
    s.background = new Color(0x0b0d12);
    lights(s);
    s.add(g);
    const b = new Box3().setFromObject(g);
    const sp = b.getBoundingSphere(new Sphere());
    const cam = new PerspectiveCamera(45, w / h, 1, sp.radius * 20);
    cam.position.copy(sp.center).add(new Vector3(...dir).normalize().multiplyScalar(sp.radius * (w > 800 ? 1.9 : 3.2)));
    cam.lookAt(sp.center);
    t.render(s, cam);
    const url = t.domElement.toDataURL('image/png');
    s.remove(g);
    return url;
  }
}
