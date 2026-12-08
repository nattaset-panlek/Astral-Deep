"""Turn node trees into FigCraft steps, with component instances inside them.

A tree is the usual kit/ui2 dict ({type, name, props, children, ...}) plus two pseudo-nodes:
  inst(component_ref, ...)  -> instance.create + overrides (properties, size, layer overrides, slot content)
  image(path, w, h)         -> image.place
and a "ref" key on any node, which names its step so later steps (other pages too) can point at it, or "motion" to animate it.
Plain subtrees stay one nested node.create; a subtree holding an instance, image or ref is flattened.
Refs are global across the whole build: components made on one page are used on the next.
"""
_n = [0]


def ref(r, field="id"):
    return {"$ref": r, "field": field}


def _new(prefix="e"):
    _n[0] += 1
    return f"{prefix}{_n[0]}"


def inst(component, name=None, set=None, over=None, slot=None, scale=None, **props):
    """component: the ref name of a main or variant set. set: component properties. over: [(layer name, node.set keys)]
    applied to the first layer of that name inside the instance. slot: (slot layer name, [children]). props: node.set keys
    on the instance itself (width, height, sizingH, x, y ...). scale: transform.scale factor (scales strokes too)."""
    return {"type": "instance", "component": component, "name": name, "set": set or {}, "over": over or [],
            "slot": slot, "scale": scale, "props": props}


def image(path, w, h, name="Image"):
    return {"type": "image", "path": path, "width": w, "height": h, "name": name}


def _special(n):
    return n.get("type") in ("instance", "image") or "ref" in n or "motion" in n or any(_special(c) for c in n.get("children", []))


def emit(node, parent=None):
    """parent: a $ref dict, an int id, or None (the page). Returns steps."""
    kind = node.get("type")
    if kind == "instance":
        return _instance(node, parent)
    if kind == "image":
        p = {k: node[k] for k in ("path", "width", "height", "name")}
        p.update({k: node[k] for k in ("x", "y") if k in node})
        if parent is not None:
            p["parent"] = parent
        return [{"command": "image.place", "params": p}]
    r = node.get("ref") or _new()
    p = {k: v for k, v in node.items() if k not in ("children", "ref", "motion")}
    p["select"] = False
    if parent is not None:
        p["parent"] = parent
    if not _special(node):
        if node.get("children"):
            p["children"] = node["children"]
        return [{"command": "node.create", "params": p, "as": r}]
    steps = [{"command": "node.create", "params": p, "as": r}]
    if "motion" in node:  # (the layer's motion as motion.replace takes it, the page timeline it loops on)
        steps += [{"command": "motion.replace", "params": {"node": ref(r), "motion": node["motion"][0]}},
                  {"command": "motion.timeline", "params": node["motion"][1]}]
    for c in node.get("children", []):
        steps += emit(c, ref(r))
    return steps


def _instance(n, parent):
    r = _new("i")
    p = {"component": ref(n["component"])}
    if parent is not None:
        p["parent"] = parent
    props = dict(n["props"])
    for k in ("x", "y"):
        if k in n:
            props[k] = n[k]
    for k in ("x", "y"):
        if k in props:
            p[k] = props.pop(k)
    steps = [{"command": "instance.create", "params": p, "as": r}]
    me = [ref(r)]
    if n.get("name"):
        props["name"] = n["name"]
    if n["set"]:
        steps.append({"command": "instance.setProperties", "params": {"ids": me, "properties": n["set"]}})
    if props:
        steps.append({"command": "node.set", "params": {"ids": me, **props}})
    for layer, keys in n["over"]:
        f = _new("f")
        steps.append({"command": "node.find", "params": {"root": ref(r), "name": layer}, "as": f})
        steps.append({"command": "node.set", "params": {"ids": [ref(f, "ids/0")], **keys}})
    if n["slot"]:
        layer, kids = n["slot"]
        f = _new("s")
        steps.append({"command": "node.find", "params": {"root": ref(r), "name": layer}, "as": f})
        for c in kids:
            steps += emit(c, ref(f, "ids/0"))
    if n["scale"]:
        steps.append({"command": "transform.scale", "params": {"ids": me, "factor": n["scale"]}})
    return steps
