using System.IO;
using UnityEngine;
using System.Collections.Generic;

public class ConfigManager : MonoBehaviour {
	public static ConfigManager Instance { get; private set; }
	public string fileName = "car_configs.json";
	public List<CarConfiguration> configs = new List<CarConfiguration>();

	void Awake() {
		if (Instance != null && Instance != this) { Destroy(gameObject); return; }
		Instance = this;
		LoadAll();
	}

	string GetPath() => Path.Combine(Application.persistentDataPath, fileName);

	public void SaveAll() {
		var wrapper = new ConfigListWrapper { items = configs.ToArray() };
		string json = JsonUtility.ToJson(wrapper, true);
		File.WriteAllText(GetPath(), json);
	}

	public void LoadAll() {
		string path = GetPath();
		if (!File.Exists(path)) { configs = new List<CarConfiguration>(); return; }
		string json = File.ReadAllText(path);
		try {
			var w = JsonUtility.FromJson<ConfigListWrapper>(json);
			configs = w != null && w.items != null ? new List<CarConfiguration>(w.items) : new List<CarConfiguration>();
		}
		catch {
			configs = new List<CarConfiguration>();
		}
	}

	public void SaveConfig(CarConfiguration c) {
		var existing = configs.Find(x => x.id == c.id);
		if (existing != null) {
			existing = c;
		}
		else {
			configs.Add(c);
		}
		SaveAll();
	}

	public void DeleteConfig(string id) {
		configs.RemoveAll(x => x.id == id);
		SaveAll();
	}
}
