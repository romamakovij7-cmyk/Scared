using UnityEngine;
using UnityEditor;
using System.IO;

public class SnowTextureGenerator
{
    [MenuItem("Tools/Generate Minecraft Snowflake")]
    public static void GenerateTexture()
    {
        int size = 8;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        // Заповнюємо прозорим фоном
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;
        tex.SetPixels(pixels);

        // Малюємо класичний піксельний хрестик 4x4 по центру
        Color white = Color.white;
        tex.SetPixel(3, 2, white);
        tex.SetPixel(4, 2, white);
        tex.SetPixel(2, 3, white);
        tex.SetPixel(3, 3, white);
        tex.SetPixel(4, 3, white);
        tex.SetPixel(5, 3, white);
        tex.SetPixel(2, 4, white);
        tex.SetPixel(3, 4, white);
        tex.SetPixel(4, 4, white);
        tex.SetPixel(5, 4, white);
        tex.SetPixel(3, 5, white);
        tex.SetPixel(4, 5, white);

        tex.Apply();

        byte[] bytes = tex.EncodeToPNG();
        string path = Application.dataPath + "/MinecraftSnowflake.png";
        File.WriteAllBytes(path, bytes);
        AssetDatabase.Refresh();
        Debug.Log("Текстуру створено: " + path);
    }
}
