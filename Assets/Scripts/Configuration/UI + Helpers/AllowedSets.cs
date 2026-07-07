using System.Collections.Generic;

public class AllowedSets {
	public HashSet<string> driveIds;
	public HashSet<string> colorIds;
	public HashSet<string> rimsIds;
	public HashSet<string> packageIds;

	public static AllowedSets All() {
		return new AllowedSets {
			driveIds = null,
			colorIds = null,
			rimsIds = null,
			packageIds = null
		};
	}
}
