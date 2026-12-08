import { Box3, Vector3, type Object3D } from 'three';
import type { PartDef, SocketDef } from './types';

export interface FbxCheck { scale: number; warnings: string[] }

/** Compare a loaded FBX with its catalog entry. FBX space = Unity space with X negated. */
export function checkFbx(partId: string, part: PartDef, root: Object3D): FbxCheck {
  const warnings: string[] = [];
  root.updateMatrixWorld(true);
  const size = new Box3().setFromObject(root).getSize(new Vector3());
  const want = Math.max(...part.size);
  const got = Math.max(size.x, size.y, size.z);
  let scale = 1;
  const ratio = got > 0 ? want / got : 1;
  if (Math.abs(Math.log10(ratio)) > 0.5) {
    scale = 10 ** Math.round(Math.log10(ratio));
    warnings.push(`${partId}: FBX units look off (x${scale}), auto-scaled`);
  }
  const eff = [size.x, size.y, size.z].map((v) => v * scale);
  const exp = part.size;
  if (eff.some((v, i) => Math.abs(v - exp[i]) > 0.5)) {
    warnings.push(`${partId}: mesh size ${eff.map((v) => v.toFixed(1)).join('x')} != catalog ${exp.join('x')}`);
  }
  const check = (s: SocketDef, empty: string) => {
    const o = root.getObjectByName(empty);
    if (!o) { warnings.push(`${partId}: FBX has no ${empty}`); return; }
    const p = o.getWorldPosition(new Vector3()).multiplyScalar(scale);
    const e = new Vector3(-s.pos[0], s.pos[1], s.pos[2]);
    if (p.distanceTo(e) > 0.05) warnings.push(`${partId}: ${empty} at ${p.toArray().map((v) => v.toFixed(2))} expected ${e.toArray()}`);
  };
  for (const s of part.sockets) check(s, `Socket_${s.name}`);
  for (const a of part.anchors) check(a, a.name);
  return { scale, warnings };
}
