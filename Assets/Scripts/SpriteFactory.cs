using UnityEngine;

// Gera sprites originais por código: robô astronauta, corpo caído e piso.
public static class SpriteFactory
{
    public static Sprite Robot(Color body, Color visor)
    {
        const int w = 64, h = 80;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float dx = (x - w / 2f) / (w / 2f);
            float dy = (y - h / 2f) / (h / 2f);
            float d = dx * dx + dy * dy;
            Color c = Color.clear;
            if (d < 0.92f)
            {
                c = body;
                // visor elíptico no terço superior
                float vx = (x - w / 2f) / (w * 0.30f);
                float vy = (y - h * 0.68f) / (h * 0.13f);
                if (vx * vx + vy * vy < 1f) c = visor;
                // mochila lateral
                if (x < 8 && y > h * 0.3f && y < h * 0.7f) c = body * 0.7f;
                // pés
                if (y < 8) c = body * 0.55f;
            }
            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
    }

    public static Sprite Body(Color body)
    {
        const int w = 80, h = 40;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float dx = (x - w / 2f) / (w / 2f);
            float dy = (y - h / 2f) / (h / 2f);
            Color c = dx * dx + dy * dy < 0.9f ? body * 0.75f : Color.clear;
            tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
    }

    public static Sprite Solid(Color color)
    {
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++) tex.SetPixel(x, y, color);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
    }
}
