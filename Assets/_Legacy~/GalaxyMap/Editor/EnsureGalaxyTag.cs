using UnityEditor;
using UnityEngine;

// MapControl selects galaxies with CompareTag("Glaxy"); make sure the tag exists in any project this folder lands in.
[InitializeOnLoad]
static class EnsureGalaxyTag
{
    const string Tag = "Glaxy";

    static EnsureGalaxyTag()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == Tag) return;

        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = Tag;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log($"Added tag '{Tag}' for GalaxyMap.");
    }
}
