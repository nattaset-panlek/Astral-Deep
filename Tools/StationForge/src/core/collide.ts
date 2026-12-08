import { Matrix4, Vector3 } from 'three';
import type { BoxDef, PartDef } from './types';

export interface Obb { c: Vector3; a: [Vector3, Vector3, Vector3]; h: [number, number, number] }

/** Collision boxes of a placed part in world space. Each box is shrunk so face-to-face contact is not a hit. */
export function obbs(part: PartDef, world: Matrix4, shrink = 0.5): Obb[] {
  return boxes(part.collide ?? [{ center: part.center, size: part.size }], world, shrink);
}

/** Landing keep-out volumes in world space (not shrunk). */
export function landingObbs(part: PartDef, world: Matrix4): Obb[] {
  return boxes(part.landing ?? [], world, 0);
}

function boxes(defs: BoxDef[], world: Matrix4, shrink: number): Obb[] {
  return defs.map((d) => {
    const m = world.clone()
      .multiply(new Matrix4().makeTranslation(...d.center))
      .multiply(new Matrix4().makeRotationY(((d.yaw ?? 0) * Math.PI) / 180));
    const x = new Vector3(), y = new Vector3(), z = new Vector3();
    m.extractBasis(x, y, z);
    return {
      c: new Vector3().setFromMatrixPosition(m),
      a: [x.normalize(), y.normalize(), z.normalize()],
      h: d.size.map((s) => Math.max(0.1, s / 2 - shrink)) as [number, number, number],
    };
  });
}

/** Separating-axis test for two oriented boxes. */
export function overlap(p: Obb, q: Obb): boolean {
  const axes: Vector3[] = [...p.a, ...q.a];
  for (const u of p.a) for (const v of q.a) {
    const c = new Vector3().crossVectors(u, v);
    if (c.lengthSq() > 1e-6) axes.push(c.normalize());
  }
  const d = new Vector3().subVectors(q.c, p.c);
  for (const L of axes) {
    let rp = 0, rq = 0;
    for (let i = 0; i < 3; i++) {
      rp += p.h[i] * Math.abs(p.a[i].dot(L));
      rq += q.h[i] * Math.abs(q.a[i].dot(L));
    }
    if (Math.abs(d.dot(L)) > rp + rq) return false;
  }
  return true;
}

export function anyOverlap(a: Obb[], b: Obb[]): boolean {
  for (const p of a) for (const q of b) if (overlap(p, q)) return true;
  return false;
}
