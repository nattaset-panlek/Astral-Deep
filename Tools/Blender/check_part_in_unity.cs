// Re-imports every FBX in the Parts folder and prints root transform, bounds, tris and Socket_/DockPoint_ transforms.
// Run: unity command script eval --file "Tools\Blender\check_part_in_unity.cs" --timeout 120
var dir = "Assets/Addressable/Stations";
UnityEditor.AssetDatabase.Refresh();
var sb = new System.Text.StringBuilder();
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Model", new[] { dir }))
{
    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
    UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
    var inst = UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path));
    sb.AppendLine($"== {System.IO.Path.GetFileNameWithoutExtension(path)} rot={inst.transform.rotation.eulerAngles} scale={inst.transform.localScale}");
    foreach (var r in inst.GetComponentsInChildren<UnityEngine.MeshRenderer>())
        sb.AppendLine($"  mesh center={r.bounds.center} size={r.bounds.size} tris={r.GetComponent<UnityEngine.MeshFilter>().sharedMesh.triangles.Length / 3}");
    foreach (var t in inst.GetComponentsInChildren<UnityEngine.Transform>())
        if (t.name.StartsWith("Socket_") || t.name.StartsWith("DockPoint_"))
            sb.AppendLine($"  {t.name} pos={t.position} fwd={t.forward}");
    UnityEngine.Object.DestroyImmediate(inst);
}
return sb.ToString();
