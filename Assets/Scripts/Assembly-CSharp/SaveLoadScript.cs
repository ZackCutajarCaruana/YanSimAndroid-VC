using System;
using System.IO;
using UnityEngine;

public class SaveLoadScript : MonoBehaviour
{
	public StudentScript Student;

	public string SerializedData;

	public string SaveFilePath;

	public int SaveProfile;

	public int SaveSlot;

	internal static string SlotDirectory(int profile, int slot)
	{
		string root = Application.isMobilePlatform ? Application.persistentDataPath : Application.streamingAssetsPath;
		return Path.Combine(root, RelativeSlotDirectory(profile, slot));
	}

	internal static string RelativeSlotDirectory(int profile, int slot)
	{
		return Path.Combine("SaveData", "Profile_" + profile, "Slot_" + slot);
	}

	internal static SaveSlotData PendingLoad;

	internal static float[] Pack(Vector3 value) => new[] { value.x, value.y, value.z };
	internal static Vector3 Unpack(float[] value) => new Vector3(value[0], value[1], value[2]);

	internal SaveSlotData.StudentRecord Capture()
	{
		return new SaveSlotData.StudentRecord
		{
			State = JsonUtility.ToJson(Student),
			Position = Pack(transform.position),
			Rotation = Pack(transform.eulerAngles)
		};
	}

	internal void Restore(SaveSlotData.StudentRecord record)
	{
		JsonUtility.FromJsonOverwrite(record.State, Student);
		transform.SetPositionAndRotation(Unpack(record.Position), Quaternion.Euler(Unpack(record.Rotation)));
	}

	internal static string LegacyPrefix(int profile, int slot) => "Profile_" + profile + "_Slot_" + slot;

	internal static SaveSlotData ReadSlot(int profile, int slot, int doorCount)
	{
		string folder = SlotDirectory(profile, slot);
		string latest = SaveSlotData.Latest(folder);
		var data = latest == null ? ReadLegacy(folder, LegacyPrefix(profile, slot), doorCount) : SaveSlotData.Read(latest);
		// Use Unity's own deserializer on a component that never enters gameplay.
		var probe = new GameObject("Save validation");
		probe.SetActive(false);
		try
		{
			var student = probe.AddComponent<StudentScript>();
			foreach (var pair in data.Students)
			{
				JsonUtility.FromJsonOverwrite(pair.Value.State, student);
				if (student.StudentID != pair.Key)
					throw new InvalidDataException("Unity could not decode a student record.");
			}
		}
		finally
		{
			Destroy(probe);
		}
		return data;
	}

	private static SaveSlotData ReadLegacy(string folder, string prefix, int doorCount)
	{
		if (string.IsNullOrEmpty(PlayerPrefs.GetString(prefix + "_DateTime")) || !Directory.Exists(folder))
			throw new InvalidDataException("The legacy slot is missing.");

		var data = new SaveSlotData
		{
			PlayerPosition = ReadLegacyVector(prefix + "_YanderePos"),
			PlayerRotation = ReadLegacyVector(prefix + "_YandereRot"),
			Time = PlayerPrefs.GetFloat(prefix + "_Time", float.NaN),
			Weekday = PlayerPrefs.GetInt(prefix + "_Weekday")
		};
		foreach (string path in Directory.GetFiles(folder, "Student_*_Data.txt"))
		{
			string[] parts = Path.GetFileName(path).Split('_');
			if (parts.Length != 3 || !int.TryParse(parts[1], out int id) || data.Students.ContainsKey(id))
				throw new InvalidDataException("Invalid legacy student filename.");
			string key = prefix + "Student_" + id;
			data.Students.Add(id, new SaveSlotData.StudentRecord
			{
				State = File.ReadAllText(path),
				Position = ReadLegacyVector(key + "_pos"),
				Rotation = ReadLegacyVector(key + "_rot")
			});
		}
		for (int id = 1; id <= 100; id++)
		{
			if (PlayerPrefs.HasKey(prefix + "Student_" + id + "_posX") && !data.Students.ContainsKey(id))
				throw new InvalidDataException("A legacy student file is missing.");
		}
		// Door IDs are assigned in order by DoorScript.Start; missing legacy keys mean closed.
		for (int id = 1; id <= doorCount; id++)
			data.Doors.Add(id, PlayerPrefs.GetInt(prefix + "_Door" + id + "_Open") == 1);
		data.Validate();
		return data;
	}

	private static float[] ReadLegacyVector(string prefix) => new[]
	{
		PlayerPrefs.GetFloat(prefix + "X", float.NaN),
		PlayerPrefs.GetFloat(prefix + "Y", float.NaN),
		PlayerPrefs.GetFloat(prefix + "Z", float.NaN)
	};
}
