using UnityEngine;

namespace ConnectFour.Runtime
{
    /// <summary>
    /// Generates crisp anti-aliased procedural 2D sprites for a minimalist UI without external texture dependencies.
    /// </summary>
    public static class ProceduralSprites
    {
        public static Sprite CreateRoundedRectSprite(int width, int height, int radius)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32[] pixels = new Color32[width * height];
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float r = Mathf.Min(radius, Mathf.Min(halfW, halfH) - 1f);

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f - halfH;
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f - halfW;
                    float qx = Mathf.Abs(px) - (halfW - r);
                    float qy = Mathf.Abs(py) - (halfH - r);

                    float dist = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                                 + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;

                    float alpha = Mathf.Clamp01(0.5f - dist);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * width + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            float border = Mathf.Max(1f, radius + 1f);
            return Sprite.Create(
                tex,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }

        public static Sprite CreateCircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32[] pixels = new Color32[size * size];
            float center = size * 0.5f;
            float radius = center - 1.5f;

            for (int y = 0; y < size; y++)
            {
                float dy = y + 0.5f - center;
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Creates a white-tinted game disc sprite with subtle recessed inner ring shading for tactile depth.
        /// </summary>
        public static Sprite CreateDiscSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32[] pixels = new Color32[size * size];
            float center = size * 0.5f;
            float radius = center - 2f;

            for (int y = 0; y < size; y++)
            {
                float dy = y + 0.5f - center;
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float edgeDist = r - radius;
                    float alpha = Mathf.Clamp01(0.5f - edgeDist);

                    // Subtle matte rim and recessed inner face
                    float normR = r / radius;
                    float shade = 1f;
                    if (normR > 0.72f && normR < 0.80f)
                    {
                        float ringT = 1f - Mathf.Abs(normR - 0.76f) / 0.04f;
                        shade = Mathf.Lerp(1f, 0.86f, Mathf.Clamp01(ringT));
                    }
                    else if (normR < 0.72f)
                    {
                        // Subtle top-left highlight, bottom-right shadow
                        float light = (-dy * 0.35f + dx * 0.15f) / radius;
                        shade = Mathf.Clamp(0.96f - light * 0.07f, 0.88f, 1f);
                    }

                    byte v = (byte)Mathf.RoundToInt(shade * 255f);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(v, v, v, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateRingSprite(int size, float thicknessRatio = 0.12f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32[] pixels = new Color32[size * size];
            float center = size * 0.5f;
            float outerR = center - 2f;
            float innerR = outerR * (1f - Mathf.Clamp(thicknessRatio, 0.04f, 0.45f));

            for (int y = 0; y < size; y++)
            {
                float dy = y + 0.5f - center;
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float outerAlpha = Mathf.Clamp01(0.5f - (r - outerR));
                    float innerAlpha = Mathf.Clamp01(0.5f - (innerR - r));
                    float alpha = Mathf.Clamp01(outerAlpha - innerAlpha);

                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite CreateSoftShadowSprite(int width, int height, int cornerRadius, int blurPadding)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32[] pixels = new Color32[width * height];
            float halfW = width * 0.5f - blurPadding;
            float halfH = height * 0.5f - blurPadding;
            float r = Mathf.Min(cornerRadius, Mathf.Min(halfW, halfH));

            for (int y = 0; y < height; y++)
            {
                float py = y + 0.5f - height * 0.5f;
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f - width * 0.5f;
                    float qx = Mathf.Abs(px) - (halfW - r);
                    float qy = Mathf.Abs(py) - (halfH - r);

                    float dist = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                                 + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;

                    float t = Mathf.Clamp01(dist / Mathf.Max(1f, blurPadding));
                    float alpha = (1f - t);
                    alpha *= alpha; // Smooth quadratic falloff

                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * width + x] = new Color32(0, 0, 0, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            float border = blurPadding + cornerRadius;
            return Sprite.Create(
                tex,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }
    }
}
