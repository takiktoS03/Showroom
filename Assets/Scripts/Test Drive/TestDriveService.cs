using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Networking;
using static UnityEngine.EventSystems.EventTrigger;
using static UnityEngine.Rendering.DebugUI.Table;

public class TestDriveService : MonoBehaviour {
	public static TestDriveService Instance { get; private set; }

	[Header("Dreamlo keys")]
	[Tooltip("Public code for reads")]
	public string publicCode;
	[Tooltip("Private code for add/delete")]
	public string privateCode;

	[Header("Network")]
	public float requestTimeout = 10f;
	private bool isFetching = false;

	private string jsonUrl => $"http://dreamlo.com/lb/{publicCode}/json";
	private string addBaseUrl => $"http://dreamlo.com/lb/{privateCode}/add";
	private string deleteBaseUrl => $"http://dreamlo.com/lb/{privateCode}/delete/";

	void Awake() {
		if (Instance != null && Instance != this) { Destroy(gameObject); return; }
		Instance = this;
	}

	// Get all reservations from dreamlo
	public void GetAllReservations(Action<bool, List<Reservation>, string> callback) {
		if (isFetching) {
			callback?.Invoke(false, null, "Already fetching");
			return;
		}
		StartCoroutine(GetAllCoroutine(callback));
	}

	IEnumerator GetAllCoroutine(Action<bool, List<Reservation>, string> callback) {
		isFetching = true;
		float start = Time.time;
		using (UnityWebRequest uwr = UnityWebRequest.Get(jsonUrl)) {
			uwr.timeout = Mathf.CeilToInt(requestTimeout);
			yield return uwr.SendWebRequest();

			double elapsed = Time.time - start;
			if (elapsed < LoaderController.Instance.minimalLoaderTime) yield return new WaitForSeconds(LoaderController.Instance.minimalLoaderTime - (float)elapsed);

#if UNITY_2020_1_OR_NEWER
			if (uwr.result == UnityWebRequest.Result.ConnectionError || uwr.result == UnityWebRequest.Result.ProtocolError)
#else
            if (uwr.isNetworkError || uwr.isHttpError)
#endif
			{
				callback?.Invoke(false, null, uwr.error);
				yield break;
			}

			string json = uwr.downloadHandler.text;

			try {
				var root = JsonUtility.FromJson<DreamloRoot>(json);
				if (root == null || root.dreamlo == null || root.dreamlo.leaderboard == null || root.dreamlo.leaderboard.entry == null) {
					callback?.Invoke(true, new List<Reservation>(), null); // no entries
					yield break;
				}

				var entries = root.dreamlo.leaderboard.entry;
				List<Reservation> list = new List<Reservation>();
				foreach (var e in entries) {
					if (e == null) continue;
					if (!string.IsNullOrEmpty(e.name) && TryParseIdKey(e.name, out DateTime dt)) {
						list.Add(new Reservation {
							id = e.name,
							name = string.IsNullOrEmpty(e.text) ? "" : e.text,
							date = dt.ToString("dd-MM-yyyy"),
							time = dt.ToString("HH:mm")
						});
					}
					else if (!string.IsNullOrEmpty(e.date) && DateTime.TryParse(e.date, out DateTime parsed)) {
						list.Add(new Reservation {
							id = e.name ?? "",
							name = e.text ?? "",
							date = parsed.ToString("dd-MM-yyyy"),
							time = parsed.ToString("HH:mm")
						});
					}
					else {
						list.Add(new Reservation { id = e.name ?? "", name = e.text ?? "", date = "", time = "" });
					}
				}
				callback?.Invoke(true, list, null);
			}
			catch (Exception ex) {
				callback?.Invoke(false, null, "JSON parse error: " + ex.Message);
			}
			finally {
				isFetching = false;
			}
		}
	}

	// Create reservation with mapping datetime to score
	public void CreateReservation(Reservation r, Action<bool, string> callback) {
		StartCoroutine(CreateReservationCoroutine(r, callback));
	}

	IEnumerator CreateReservationCoroutine(Reservation r, Action<bool, string> callback) {
		// validate
		if (!TryParseUiDateTime(r.date, r.time, out DateTime dt)) {
			callback?.Invoke(false, "Invalid date/time");
			yield break;
		}

		string idKey = dt.ToString("dd-MM-yyyy-HH-mm"); // safe key to use as dreamlo 'name'
		string userText = string.IsNullOrEmpty(r.name) ? "" : r.name;

		// BUILD URL: /add/{name}/{score}/0/{text}
		string url = $"{addBaseUrl}/{UnityWebRequest.EscapeURL(idKey)}/0/0/{UnityWebRequest.EscapeURL(userText)}";

		float start = Time.time;
		using (UnityWebRequest uwr = UnityWebRequest.Get(url)) {
			uwr.timeout = Mathf.CeilToInt(requestTimeout);
			yield return uwr.SendWebRequest();

			double elapsed = Time.time - start;
			if (elapsed < LoaderController.Instance.minimalLoaderTime) yield return new WaitForSeconds(LoaderController.Instance.minimalLoaderTime - (float)elapsed);

#if UNITY_2020_1_OR_NEWER
			if (uwr.result == UnityWebRequest.Result.ConnectionError || uwr.result == UnityWebRequest.Result.ProtocolError)
#else
            if (uwr.isNetworkError || uwr.isHttpError)
#endif
			{
				callback?.Invoke(false, uwr.error);
				yield break;
			}

			// Dreamlo zwróci prosty tekst (OK) — traktujemy to jako success
			callback?.Invoke(true, null);
		}
	}

	public IEnumerator DeleteReservationCoroutine(string entryId, Action<bool> onDone = null) {
		using (UnityWebRequest www = UnityWebRequest.Get(deleteBaseUrl + entryId)) {
			yield return www.SendWebRequest();

			if (www.result != UnityWebRequest.Result.Success) {
				Debug.LogError($"[Dreamlo] Delete error: {www.error}");
				onDone?.Invoke(false);
			}
			else {
				//Debug.Log($"[Dreamlo] Deleted entry {entryId}");
				onDone?.Invoke(true);
			}
		}
	}

	// parse a key of form yyyy-MM-dd-HH-mm into date and time
	private static bool TryParseIdKey(string key, out DateTime dt) {
		dt = default;
		if (string.IsNullOrEmpty(key)) return false;
		string[] formats = new[] { "dd-MM-yyyy-HH-mm", "d-M-yyyy-HH-mm", "yyyy-MM-dd-HH-mm", "yyyy-M-d-HH-mm" };
		return DateTime.TryParseExact(key, formats, System.Globalization.CultureInfo.InvariantCulture,
			System.Globalization.DateTimeStyles.None, out dt)
			|| DateTime.TryParse(key, out dt);
	}

	private bool TryParseUiDateTime(string uiDate, string uiTime, out DateTime dt) {
		dt = default;
		string[] dateFormats = new[] { "dd-MM-yyyy", "d-M-yyyy" };
		if (!DateTime.TryParseExact(uiDate, dateFormats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime datePart))
			return false;

		if (!TimeSpan.TryParse(uiTime, out TimeSpan ts)) return false;

		dt = new DateTime(datePart.Year, datePart.Month, datePart.Day, ts.Hours, ts.Minutes, 0, DateTimeKind.Utc);
		return true;
	}

	// Pomocniczy wrapper żeby JsonUtility mogło zserializować tablicę
	//[Serializable]
	//private class ReservationsArrayWrapper {
	//	public Reservation[] items;
	//}
	[Serializable] private class DreamloRoot { public DreamloWrapper dreamlo; }
	[Serializable] private class DreamloWrapper { public DreamloLeaderboard leaderboard; }
	[Serializable] private class DreamloLeaderboard { public DreamloEntry[] entry; }
	[Serializable] private class DreamloEntry { public string name; public string score; public string text; public string date; public string seconds; }
}
