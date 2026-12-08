using System.IO;
using System.Linq;
using System.Text;
using AstralDeep.Data;
using UnityEditor;
using UnityEngine;

namespace AstralDeep.Editor
{
    /// <summary>
    /// Reads Assets/Addressable/Skins/&lt;ship&gt;/&lt;skin&gt;/ and adds an appearance item to Item.json for each new one.
    /// The folder is addressable as a whole, so the textures themselves need no registering.
    /// </summary>
    public static class ShipSkinSync
    {
        #region Constants
        public const string SkinFolder = "Assets/Addressable/Skins";
        private const string TablePath = "Assets/Addressable/Data/Item.json";
        #endregion

        #region Menu
        [MenuItem("Astral Deep/Sync Ship Skins")]
        public static void Sync()
        {
            ItemDatabase database = ItemDatabase.FromJson(File.ReadAllText(TablePath));

            var found = Directory.GetDirectories(SkinFolder)
                .SelectMany(ship => Directory.GetDirectories(ship)
                    .Select(skin => (Ship: Path.GetFileName(ship), Id: Path.GetFileName(skin), Folder: skin.Replace('\\', '/'))))
                .ToArray();

            foreach ((string ship, string id, string folder) in found)
            {
                string[] files = new[] { AppearanceItem.BaseFile, AppearanceItem.DecorationFile }
                    .Where(file => File.Exists($"{folder}/{file}.png"))
                    .ToArray();

                foreach (string png in Directory.GetFiles(folder, "*.png"))
                {
                    if (!files.Contains(Path.GetFileNameWithoutExtension(png)))
                        Debug.LogWarning($"Skin file ignored, name it {AppearanceItem.BaseFile}.png or {AppearanceItem.DecorationFile}.png: {png}");
                }

                database.RegisterAppearance(ship, id, files);
            }

            foreach (AppearanceItem row in database.Items.OfType<AppearanceItem>().Where(row => found.All(skin => $"{skin.Ship}/{skin.Id}" != row.Key)))
                Debug.LogWarning($"Item.json lists the appearance '{row.Key}' but it has no folder.");

            string json = database.ToJson();
            if (json != File.ReadAllText(TablePath))
            {
                File.WriteAllText(TablePath, json, new UTF8Encoding(false));
                AssetDatabase.ImportAsset(TablePath);
            }
            Debug.Log($"Ship skins synced: {found.Length}.");
        }
        #endregion
    }
}
