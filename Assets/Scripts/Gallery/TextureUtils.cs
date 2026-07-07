using UnityEngine;

public static class TextureUtils {
	/// <summary>
	/// Center-crop source texture to match target aspect, then scale to exact target size (bilinear).
	/// Returns a new Texture2D (RGBA32) of size targetWidth x targetHeight.
	/// </summary>
	public static Texture2D GenerateThumbnail(Texture2D src, int targetWidth, int targetHeight) {
		if (src == null) return null;
		int sourceWidth = src.width;
		int sourceHeight = src.height;
		if (sourceWidth == 0 || sourceHeight == 0) return null;

		float srcAspect = sourceWidth / (float)sourceHeight;
		float targetAspect = targetWidth / (float)targetHeight;

		// compute crop rect in source pixels
		int cropW = sourceWidth;
		int cropH = sourceHeight;
		int offsetX = 0;
		int offsetY = 0;

		if (!Mathf.Approximately(srcAspect, targetAspect)) { // no crop needed
			if (srcAspect > targetAspect) {
				// source is wider -> crop width
				cropH = sourceHeight;
				cropW = Mathf.RoundToInt(targetAspect * cropH);
				offsetX = (sourceWidth - cropW) / 2;
				offsetY = 0;
			}
			else {
				// source is taller -> crop height
				cropW = sourceWidth;
				cropH = Mathf.RoundToInt(cropW / targetAspect);
				offsetY = (sourceHeight - cropH) / 2;
				offsetX = 0;
			}
		}

		// normalized bounds
		cropW = Mathf.Clamp(cropW, 1, sourceWidth);
		cropH = Mathf.Clamp(cropH, 1, sourceHeight);
		offsetX = Mathf.Clamp(offsetX, 0, sourceWidth - cropW);
		offsetY = Mathf.Clamp(offsetY, 0, sourceHeight - cropH);

		// Extract pixels of crop (requires readable src)
		Color[] pixels;
		try {
			pixels = src.GetPixels(offsetX, offsetY, cropW, cropH);
		}
		catch (UnityException ex) {
			Debug.LogWarning($"GenerateThumbnail: source texture not readable: {ex.Message}");
			// fallback: attempt GPU approach (blit whole src to RT and read scaled area)
			return GenerateThumbnailFallback(src, targetWidth, targetHeight);
		}

		Texture2D cropped = new Texture2D(cropW, cropH, TextureFormat.RGBA32, false);
		cropped.filterMode = FilterMode.Bilinear;
		cropped.SetPixels(pixels);
		cropped.Apply();

		// scale cropped -> RenderTexture (GPU) for bilinear quality & speed
		Texture2D dst = new Texture2D(targetWidth, targetHeight, TextureFormat.RGBA32, false);
		var rt = RenderTexture.GetTemporary(targetWidth, targetHeight, 0, RenderTextureFormat.ARGB32);
		var prev = RenderTexture.active;

		// Blit cropped into RT (scales with bilinear sampling)
		Graphics.Blit(cropped, rt);

		// Read back
		RenderTexture.active = rt;
		dst.ReadPixels(new Rect(0, 0, targetWidth, targetHeight), 0, 0);
		dst.Apply();

		// restore and cleanup
		RenderTexture.active = prev;
		RenderTexture.ReleaseTemporary(rt);
		// destroy intermediate cropped texture to avoid memory leak
		Object.Destroy(cropped);

		dst.filterMode = FilterMode.Bilinear;
		return dst;
	}

	// Simple fallback: scale whole src to target (no crop). Used if src not readable.
	private static Texture2D GenerateThumbnailFallback(Texture2D src, int targetWidth, int targetHeight) {
		var dst = new Texture2D(targetWidth, targetHeight, TextureFormat.RGBA32, false);
		var rt = RenderTexture.GetTemporary(targetWidth, targetHeight, 0, RenderTextureFormat.ARGB32);
		var prev = RenderTexture.active;

		// Bind src as a temporary texture - Graphics.Blit accepts a Texture
		Graphics.Blit(src, rt);

		RenderTexture.active = rt;
		dst.ReadPixels(new Rect(0, 0, targetWidth, targetHeight), 0, 0);
		dst.Apply();

		RenderTexture.active = prev;
		RenderTexture.ReleaseTemporary(rt);

		dst.filterMode = FilterMode.Bilinear;
		return dst;
	}
}
