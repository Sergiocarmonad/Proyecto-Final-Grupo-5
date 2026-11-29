using UnityEngine;

// foto borrosa
public static class JohannaBlur
{
    public static RenderTexture Make(Texture2D photo, int steps)
    {
        // copia con colores bien
        Texture2D copy = new Texture2D(photo.width, photo.height, TextureFormat.RGB24, false, false);
        copy.SetPixels32(photo.GetPixels32());
        copy.Apply();

        Texture current = copy;
        int width = photo.width;
        int height = photo.height;

        // achicar
        for (int i = 0; i < steps; i++)
        {
            width = width / 2;
            height = height / 2;
            current = Resize(current, width, height);
        }

        // agrandar suave
        for (int i = 0; i < 2; i++)
        {
            width = width * 2;
            height = height * 2;
            current = Resize(current, width, height);
        }

        return (RenderTexture)current;
    }

    private static RenderTexture Resize(Texture source, int width, int height)
    {
        RenderTexture result = new RenderTexture(width, height, 0);
        result.filterMode = FilterMode.Bilinear;
        Graphics.Blit(source, result);
        Object.Destroy(source);
        return result;
    }
}
