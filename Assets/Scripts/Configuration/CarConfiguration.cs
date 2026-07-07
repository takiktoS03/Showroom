using System;

[Serializable]
public class CarConfiguration {
	public string id;            // eg. "cfg-20250825-1530"
	public string name;          
	public string createdAt;     // ISO string
	public string lastSavedAt;   // ISO string

	public string versionId;     // references (id/string)
	public string driveId;
	public string colorId;
	public string rimsId;
	public string rimsColorHex;
	public string[] packageIds;
}

[Serializable]
public class ConfigListWrapper {
	public CarConfiguration[] items;
}
