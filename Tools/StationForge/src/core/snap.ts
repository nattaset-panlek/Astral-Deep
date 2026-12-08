import { Matrix4, Vector3 } from 'three';
import type { SocketDef, V3 } from './types';

// Matrices here are plain numbers in Unity space (no handedness assumed). Only rendering mirrors X.

/** Frame at a socket: +Z = normal, +Y = Unity up projected on the mating plane (Unity +Z if normal is vertical). */
export function socketFrame(s: { pos: V3; normal: V3 }): Matrix4 {
  const f = new Vector3(...s.normal).normalize();
  const up = Math.abs(f.y) > 0.99 ? new Vector3(0, 0, 1) : new Vector3(0, 1, 0);
  up.addScaledVector(f, -up.dot(f)).normalize();
  const r = new Vector3().crossVectors(up, f).normalize();
  return new Matrix4().makeBasis(r, up, f).setPosition(...s.pos);
}

/** World matrix of a child part so its socket sits on the parent socket with the opposite normal. */
export function childWorld(parentWorld: Matrix4, parentSock: SocketDef, childSock: SocketDef, rollDeg = 0): Matrix4 {
  const roll = new Matrix4().makeRotationZ((rollDeg * Math.PI) / 180);
  const flip = new Matrix4().makeRotationY(Math.PI);
  return parentWorld.clone()
    .multiply(socketFrame(parentSock))
    .multiply(roll)
    .multiply(flip)
    .multiply(socketFrame(childSock).invert());
}

const MIRROR_X = new Matrix4().makeScale(-1, 1, 1);

/** Unity-space matrix -> three.js-space matrix for objects whose geometry is in FBX space (= Unity with X negated). */
export function toThreeMatrix(m: Matrix4): Matrix4 {
  return MIRROR_X.clone().multiply(m).multiply(MIRROR_X);
}

export const toThreeVec = (v: V3): Vector3 => new Vector3(-v[0], v[1], v[2]);
