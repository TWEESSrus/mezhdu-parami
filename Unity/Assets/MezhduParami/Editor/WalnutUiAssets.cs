using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace MezhduParami.Editor
{
    public static class WalnutUiAssets
    {
        private const string Root = "Assets/MezhduParami/Art/UI/Walnut/";
        public static Sprite Frame { get; private set; }
        public static Sprite Button { get; private set; }
        public static Sprite[] Items { get; private set; }
        public static Material IconMaterial { get; private set; }
        private static bool ready;
        private static readonly string[] Names = { "BlueTextbook", "Sandwich", "EnergyDrink", "TrainingCourse", "CommunicationGuide" };

        public static void Ensure()
        {
            if (ready) return;
            Import(Root + "WalnutFrame.png", new[] { "WalnutFrame" }, new Vector4(140, 140, 140, 140));
            Import(Root + "WalnutButton.png", new[] { "WalnutButton" }, new Vector4(150, 64, 150, 64));
            Import(Root + "StudentItems.png", Names, Vector4.zero);
            Frame = SpriteAt("WalnutFrame.png", "WalnutFrame");
            Button = SpriteAt("WalnutButton.png", "WalnutButton");
            Items = Names.Select(n => SpriteAt("StudentItems.png", n)).ToArray();
            string materialPath = Root + "ItemCutout.mat";
            IconMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (IconMaterial == null)
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "ItemCutout.shader");
                if (shader == null) throw new InvalidOperationException("Missing item UI shader.");
                IconMaterial = new Material(shader);
                IconMaterial.SetFloat("_Cutoff", .6f);
                AssetDatabase.CreateAsset(IconMaterial, materialPath);
            }
            ready = true;
        }

        private static Sprite SpriteAt(string path, string name) => AssetDatabase.LoadAllAssetsAtPath(Root + path)
            .OfType<Sprite>().Single(s => s.name == name);

        private static void Import(string path, string[] names, Vector4 border)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing UI texture: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories(); factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) throw new InvalidOperationException("Sprite provider unavailable.");
            provider.InitSpriteEditorDataProvider();
            var editor = provider.GetDataProvider<ISpriteFrameEditCapability>();
            if (editor == null) throw new InvalidOperationException("Sprite editing is unsupported.");
            var capabilities = editor.GetEditCapability();
            foreach (var capability in new[] { EEditCapability.CreateAndDeleteSprite, EEditCapability.EditSpriteRect,
                EEditCapability.EditPivot, EEditCapability.EditBorder })
                if (!capabilities.HasCapability(capability)) throw new InvalidOperationException("Unsupported sprite edit: " + capability);

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path))) throw new InvalidOperationException("Invalid PNG: " + path);
            var pixels = texture.GetPixels32();
            int width = texture.width, height = texture.height;
            var old = provider.GetSpriteRects();
            var rects = new SpriteRect[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var cell = names.Length == 1 ? new RectInt(0, 0, width, height)
                    : new RectInt(i % 3 * width / 3, (1 - i / 3) * height / 2, width / 3, height / 2);
                var bounds = VisibleBounds(pixels, width, cell);
                var existing = old.FirstOrDefault(r => r.name == names[i]);
                rects[i] = new SpriteRect { name = names[i], rect = bounds, pivot = new Vector2(.5f, .5f),
                    alignment = SpriteAlignment.Center, border = border,
                    spriteID = existing != null ? existing.spriteID : GUID.Generate() };
            }
            UnityEngine.Object.DestroyImmediate(texture);
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
                rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
        }

        private static Rect VisibleBounds(Color32[] pixels, int width, RectInt cell)
        {
            int minX = cell.xMax, minY = cell.yMax, maxX = cell.xMin, maxY = cell.yMin;
            for (int y = cell.yMin; y < cell.yMax; y++)
                for (int x = cell.xMin; x < cell.xMax; x++)
                    if (pixels[y * width + x].a >= 153)
                    { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
            if (maxX <= minX || maxY <= minY) throw new InvalidOperationException("Empty UI sprite.");
            return new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }
    }
}
