using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using System.IO;

public class GalleryImageCache : MonoBehaviour {
	public static GalleryImageCache Instance { get; private set; }

	private string cacheFolder;

	// caches in-memory
	private Dictionary<string, Texture2D> originalCache = new Dictionary<string, Texture2D>();
	private Dictionary<string, Texture2D> thumbCache = new Dictionary<string, Texture2D>();

	void Awake() {
		if (Instance != null && Instance != this) { Destroy(gameObject); return; }
		Instance = this;
		cacheFolder = Path.Combine(Application.persistentDataPath, "gallerycache");
		if (!Directory.Exists(cacheFolder)) Directory.CreateDirectory(cacheFolder);
	}

	// Start loading (download + create thumb) and write to disk
	public IEnumerator GetThumbnailCoroutine(string url, int tw, int th) {
		if (thumbCache.ContainsKey(url)) yield break;
		// if already on disk, load
		string safe = SafeFileName(url);
		string thumbPath = Path.Combine(cacheFolder, safe + $"_thumb_{tw}x{th}.png");
		if (File.Exists(thumbPath)) {
			var bytes = File.ReadAllBytes(thumbPath);
			var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
			tex.LoadImage(bytes);
			tex.Apply();
			thumbCache[url] = tex;
			yield break;
		}

		// if original cached in memory, use it
		if (originalCache.TryGetValue(url, out Texture2D orig)) {
			var thumb = TextureUtils.GenerateThumbnail(orig, tw, th);
			thumbCache[url] = thumb;
			// write to disk async? do now:
			File.WriteAllBytes(thumbPath, thumb.EncodeToPNG());
			yield break;
		}

		// else download original
		using (UnityWebRequest uwr = UnityWebRequestTexture.GetTexture(url)) {
			uwr.timeout = 25;
			yield return uwr.SendWebRequest();
#if UNITY_2020_1_OR_NEWER
			if (uwr.result == UnityWebRequest.Result.ConnectionError || uwr.result == UnityWebRequest.Result.ProtocolError) {
#else
            if (uwr.isNetworkError || uwr.isHttpError) {
#endif
				Debug.LogWarning("Image download failed: " + uwr.error + " url: " + url);
				yield break;
			}
			var tex = DownloadHandlerTexture.GetContent(uwr);
			if (tex == null) yield break;

			originalCache[url] = tex;
			// save original optionally
			string origPath = Path.Combine(cacheFolder, safe + "_orig.png");
			if (!File.Exists(origPath)) {
				File.WriteAllBytes(origPath, tex.EncodeToPNG());
			}
			// create thumb
			var thumb = TextureUtils.GenerateThumbnail(tex, tw, th);
			thumbCache[url] = thumb;
			File.WriteAllBytes(thumbPath, thumb.EncodeToPNG());
		}
	}

	public Texture2D GetThumbnail(string url) {
		if (thumbCache.TryGetValue(url, out var t)) return t;
		// try disk quickly
		string safe = SafeFileName(url);
		string[] files = Directory.GetFiles(cacheFolder, safe + "_thumb_*");
		if (files.Length > 0) {
			var bytes = File.ReadAllBytes(files[0]);
			var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
			tex.LoadImage(bytes);
			tex.Apply();
			thumbCache[url] = tex;
			return tex;
		}
		return null;
	}

	public IEnumerator GetOriginalCoroutine(string url) {
		if (originalCache.ContainsKey(url)) yield break;
		string safe = SafeFileName(url);
		string origPath = Path.Combine(cacheFolder, safe + "_orig.png");
		if (File.Exists(origPath)) {
			var bytes = File.ReadAllBytes(origPath);
			var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
			tex.LoadImage(bytes);
			tex.Apply();
			originalCache[url] = tex;
			yield break;
		}

		using (UnityWebRequest uwr = UnityWebRequestTexture.GetTexture(url)) {
			uwr.timeout = 20;
			yield return uwr.SendWebRequest();
#if UNITY_2020_1_OR_NEWER
			if (uwr.result == UnityWebRequest.Result.ConnectionError || uwr.result == UnityWebRequest.Result.ProtocolError) {
#else
            if (uwr.isNetworkError || uwr.isHttpError) {
#endif
				Debug.LogWarning("Image download failed: " + uwr.error);
				yield break;
			}
			var tex = DownloadHandlerTexture.GetContent(uwr);
			originalCache[url] = tex;
			File.WriteAllBytes(origPath, tex.EncodeToPNG());
		}
	}

	public Texture2D GetOriginal(string url) {
		if (originalCache.TryGetValue(url, out var t)) return t;
		string safe = SafeFileName(url);
		string origPath = Path.Combine(cacheFolder, safe + "_orig.png");
		if (File.Exists(origPath)) {
			var bytes = File.ReadAllBytes(origPath);
			var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
			tex.LoadImage(bytes);
			tex.Apply();
			originalCache[url] = tex;
			return tex;
		}
		return null;
	}

	string SafeFileName(string url) {
		// simple hash to avoid invalid chars
		uint h = Crc32(url);
		return h.ToString("X");
	}

	// cheap CRC32 implementation
	uint Crc32(string s) {
		unchecked {
			uint crc = 2166136261u;
			foreach (byte b in System.Text.Encoding.UTF8.GetBytes(s)) {
				crc ^= b;
				crc *= 16777619u;
			}
			return crc;
		}
	}
}
