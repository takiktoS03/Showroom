using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TestDriveUIController : MonoBehaviour {
	[Header("Inputs")]
	public TMP_InputField nameInput;
	public TMP_Dropdown dateDropdown;   // DD-MM-YYYY
	public TMP_Dropdown datePickDropdown;   // DD-MM-YYYY
	public TMP_Dropdown timeDropdown;   // HH:mm

	[Header("Buttons")]
	public Button submitButton;
	public Button refreshButton;

	[Header("Loader & messages")]
	public LoaderController loader;
	public GameObject listLoaderObj;
	public GameObject listContentObj;
	public TMP_Text messageText;
	[SerializeField] private ConfirmationPopup confirmationPopup;

	[Header("List")]
	public Transform listContainer;   // content parent
	public GameObject entryPrefab;    // prefab with ReservationEntryUI

	[Header("Defaults")]
	public int daysToGenerate = 14;
	public int startHour = 9;
	public int endHour = 17;
	public int slotMinutes = 30;

	private Coroutine loaderCoroutine;
	private float loaderStartTime;
	private bool isLoadingUI = false;
	private string datesFileName = "testdrive_dates.json";
	private List<string> availableDates = new List<string>();

	private void Start() {
		// make sure there is only one listener on button
		submitButton.onClick.RemoveAllListeners();
		refreshButton.onClick.RemoveAllListeners();

		submitButton.onClick.AddListener(OnSubmitClicked);
		refreshButton.onClick.AddListener(OnRefreshClicked);

		LoadOrGenerateDates();
		PopulateDateDropdown();
		PopulateTimeDropdown();

		// Auto refresh for first date
		if (dateDropdown.options.Count > 0) {
			RefreshForDate(datePickDropdown.options[datePickDropdown.value].text);
		}
	}

	#region UI callbacks

	public void OnSubmitClicked() {
		string name = nameInput.text.Trim();
		string date = dateDropdown.options[dateDropdown.value].text;
		string time = timeDropdown.options[timeDropdown.value].text;

		if (string.IsNullOrEmpty(date) || string.IsNullOrEmpty(time)) {
			ShowMessage("Wybierz datę i godzinę.");
			return;
		}

		if (!TryConvertUiDateAndTimeToId(date, time, out string idKey)) {
			ShowMessage("Błąd formatu daty/godziny.");
			return;
		}

		// loader on
		loader.SetLoader(listLoaderObj, listContentObj, true);

		// download all and check if already exists
		TestDriveService.Instance.GetAllReservations((ok, list, err) => {
			if (!ok) {
				loader.SetLoader(listLoaderObj, listContentObj, false);
				ShowMessage("Błąd połączenia: " + err);
				return;
			}

			bool occupied = list.Exists(x => x.id == idKey);
			if (occupied) {
				loader.SetLoader(listLoaderObj, listContentObj, false);
				ShowMessage("Ten time slot jest już zajęty.");
				return;
			}

			Reservation r = new Reservation { id = idKey, name = name, date = date, time = time };
			TestDriveService.Instance.CreateReservation(r, (createdOk, err2) => {
				loader.SetLoader(listLoaderObj, listContentObj, false);
				if (!createdOk) {
					ShowMessage("Błąd zapisu: " + err2);
					return;
				}
				ShowMessage("Zapisano pomyślnie.");
				int index = dateDropdown.options.FindIndex(o => o.text == date);
				datePickDropdown.value = index;
				RefreshForDate(date);
			});
		});
	}

	public void OnRefreshClicked() {
		if (isLoadingUI) return;
		if (datePickDropdown.options.Count == 0) { ShowMessage("Brak dat."); return; }
		string date = datePickDropdown.options[datePickDropdown.value].text;
		RefreshForDate(date);
	}

	public void OnDeleteEntryClicked(string entryId) {
		confirmationPopup.ShowLocalized(
			"PTestDriveTitle",
			"PTestDriveDesc",
			"PMainBut",
			"PAltBut",
			() => {
				StartCoroutine(TestDriveService.Instance.DeleteReservationCoroutine(entryId, success =>
				{
					if (success) {
						OnRefreshClicked();
					}
				}));
				StartCoroutine(confirmationPopup.Hide());
			},
			() => {
				StartCoroutine(confirmationPopup.Hide());
			}
		);
	}

	#endregion

	#region Helper UI

	// helper creating idKey same way as service
	private bool TryConvertUiDateAndTimeToId(string uiDate, string uiTime, out string idKey) {
		idKey = null;
		if (!DateTime.TryParseExact(uiDate, new[] { "dd-MM-yyyy", "d-M-yyyy" }, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime datePart))
			return false;
		if (!TimeSpan.TryParse(uiTime, out TimeSpan ts)) return false;
		DateTime dt = new DateTime(datePart.Year, datePart.Month, datePart.Day, ts.Hours, ts.Minutes, 0, DateTimeKind.Utc);
		idKey = dt.ToString("dd-MM-yyyy-HH-mm");
		return true;
	}

	private void RefreshForDate(string date) {
		if (isLoadingUI) return;
		isLoadingUI = true;
		loader.SetLoader(listLoaderObj, listContentObj, true);
		ClearList();

		TestDriveService.Instance.GetAllReservations((ok, list, err) => {
			if (!ok) {
				loader.SetLoader(listLoaderObj, listContentObj, false);
				isLoadingUI = false;
				ShowMessage("Błąd pobierania: " + err);
				return;
			}

			var filtered = list.FindAll(x => x.date == date);
			PopulateList(filtered);
			loader.SetLoader(listLoaderObj, listContentObj, false);
			isLoadingUI = false;
			ShowMessage($"Załadowano {filtered.Count} rezerwacji.");
		});
	}

	private void PopulateList(List<Reservation> list) {
		if (listContainer == null || entryPrefab == null) {
			Debug.LogWarning("PopulateListSafe: missing listContainer or entryPrefab");
			return;
		}

		list.Sort((a, b) => string.Compare(a.time, b.time, StringComparison.Ordinal));
		foreach (var r in list) {
			if (r == null) continue;
			var go = Instantiate(entryPrefab, listContainer);
			var ui = go.GetComponent<ReservationEntryUI>();
			ui.Setup(r, OnDeleteEntryClicked);
		}
	}

	private void ClearList() {
		for (int i = listContainer.childCount - 1; i >= 0; --i)
			Destroy(listContainer.GetChild(i).gameObject);
	}

	private void ShowMessage(string txt) { if (messageText != null) messageText.text = txt; }

	#endregion

	#region Date/Time generation + persistence

	private void LoadOrGenerateDates() {
		string path = System.IO.Path.Combine(Application.persistentDataPath, datesFileName);
		if (System.IO.File.Exists(path)) {
			try {
				string json = System.IO.File.ReadAllText(path);
				var wrapper = JsonUtility.FromJson<DateListWrapper>(json);
				if (wrapper != null && wrapper.dates != null && wrapper.dates.Length > 0) {
					availableDates = new List<string>(wrapper.dates);
					return;
				}
			}
			catch { /* ignore and generate */ }
		}

		// if file doesn't exist, generate next days
		availableDates.Clear();
		DateTime now = DateTime.Today;
		for (int i = 0; i < daysToGenerate; i++) {
			availableDates.Add(now.AddDays(i).ToString("dd-MM-yyyy"));
		}

		SaveDatesToFile();
	}

	private void SaveDatesToFile() {
		string path = System.IO.Path.Combine(Application.persistentDataPath, datesFileName);
		var wrapper = new DateListWrapper { dates = availableDates.ToArray() };
		string json = JsonUtility.ToJson(wrapper, true);
		System.IO.File.WriteAllText(path, json);
	}

	private void PopulateDateDropdown() {
		dateDropdown.ClearOptions();
		datePickDropdown.ClearOptions();
		var opts = new List<TMP_Dropdown.OptionData>();
		foreach (var d in availableDates) opts.Add(new TMP_Dropdown.OptionData(d));
		dateDropdown.AddOptions(opts);
		datePickDropdown.AddOptions(opts);
	}

	private void PopulateTimeDropdown() {
		timeDropdown.ClearOptions();
		var opts = new List<TMP_Dropdown.OptionData>();
		for (int h = startHour; h <= endHour; h++) {
			for (int m = 0; m < 60; m += slotMinutes) {
				string t = new DateTime(1, 1, 1, h, m, 0).ToString("HH:mm");
				opts.Add(new TMP_Dropdown.OptionData(t));
			}
		}
		timeDropdown.AddOptions(opts);
	}

	[Serializable]
	private class DateListWrapper { public string[] dates; }

	#endregion
}
