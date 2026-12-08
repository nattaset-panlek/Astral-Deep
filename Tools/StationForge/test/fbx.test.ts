import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { Euler, Quaternion, Vector3 } from 'three';
import { FBXLoader } from 'three/addons/loaders/FBXLoader.js';
import { describe, expect, it } from 'vitest';
import { checkFbx } from '../src/core/fbxcheck';
import { socketFrame } from '../src/core/snap';
import { catalog, PARTS_DIR } from './helpers';

const load = (mesh: string) => {
  const b = readFileSync(join(PARTS_DIR, mesh));
  return new FBXLoader().parse(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength) as ArrayBuffer, '');
};

describe.runIf(existsSync(PARTS_DIR))('real part FBX files match the catalog', () => {
  const have = Object.entries(catalog.parts).filter(([, p]) => existsSync(join(PARTS_DIR, p.mesh)));
  it('found all 16 parts', () => expect(have.length).toBe(16));

  it.each(have.map(([id]) => id))('%s: size, socket positions and units', (id) => {
    const part = catalog.parts[id];
    const r = checkFbx(id, part, load(part.mesh));
    expect(r.warnings).toEqual([]);
  });

  it('socket empty orientation: FBX local +Z is the catalog normal (X negated), local +Y is the frame up', () => {
    const part = catalog.parts.PART_ARM_TRUSS;
    const root = load(part.mesh);
    root.updateMatrixWorld(true);
    for (const s of part.sockets) {
      const o = root.getObjectByName(`Socket_${s.name}`)!;
      const q = o.getWorldQuaternion(new Quaternion());
      const z = new Vector3(0, 0, 1).applyQuaternion(q);
      const y = new Vector3(0, 1, 0).applyQuaternion(q);
      const f = socketFrame(s);
      const up = new Vector3().setFromMatrixColumn(f, 1);
      expect(z.distanceTo(new Vector3(-s.normal[0], s.normal[1], s.normal[2])), `${s.name} normal`).toBeLessThan(1e-3);
      expect(y.distanceTo(new Vector3(-up.x, up.y, up.z)), `${s.name} up`).toBeLessThan(1e-3);
    }
    void Euler;
  });
});
