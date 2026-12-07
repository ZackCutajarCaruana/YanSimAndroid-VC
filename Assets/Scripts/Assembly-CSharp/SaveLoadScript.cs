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

	private void DetermineFilePath()
	{
		SaveProfile = GameGlobals.Profile;
		SaveSlot = PlayerPrefs.GetInt("SaveSlot");
		SaveFilePath = Path.Combine(SlotDirectory(SaveProfile, SaveSlot), "Student_" + Student.StudentID + "_Data.txt");
	}

	public void SaveData()
	{
		DetermineFilePath();
		SerializedData = JsonUtility.ToJson(Student);
		Directory.CreateDirectory(Path.GetDirectoryName(SaveFilePath));
		File.WriteAllText(SaveFilePath, SerializedData);
		PlayerPrefs.SetFloat("Profile_" + SaveProfile + "_Slot_" + SaveSlot + "Student_" + Student.StudentID + "_posX", base.transform.position.x);
		PlayerPrefs.SetFloat("Profile_" + SaveProfile + "_Slot_" + SaveSlot + "Student_" + Student.StudentID + "_posY", base.transform.position.y);
		PlayerPrefs.SetFloat("Profile_" + SaveProfile + "_Slot_" + SaveSlot + "Student_" + Student.StudentID + "_posZ", base.transform.position.z);
		PlayerPrefs.SetFloat("Profile_" + SaveProfile + "_Slot_" + SaveSlot + "Student_" + Student.StudentID + "_rotX", base.transform.eulerAngles.x);
		PlayerPrefs.SetFloat("Profile_" + SaveProfile + "_Slot_" + SaveSlot + "Student_" + Student.StudentID + "_rotY", base.transform.eulerAngles.y);
		PlayerPrefs.SetFloat("Profile_" + SaveProfile + "_Slot_" + SaveSlot + "Student_" + Student.StudentID + "_rotZ", base.transform.eulerAngles.z);
	}

	public void LoadData()
	{
		DetermineFilePath();
		if (File.Exists(SaveFilePath))
		{
			string json = File.ReadAllText(SaveFilePath);
			JsonUtility.FromJsonOverwrite(json, Student);
			base.transform.position = new Vector3(PlayerPrefs.GetFloat("Profile_" + SaveProfile + "_Slot_" + SaveSlot + "Student_" + Student.StudentID + "_posX"), PlayerPrefs.GetFloat("Profile_" + SaveProfile + "_Slot_" + SaveSlot + "Student_" + Student.StudentID + "_posY"), PlayerPrefs.GetFloat("Profile_" + SaveProfile + "_Slot_" + SaveSlot + "Student_" + Student.StudentID + "_posZ"));
			base.transform.eulerAngles = new Vector3(PlayerPrefs.GetFloat("Profile_" + SaveProfile + "_Slot_" + SaveSlot + "Student_" + Student.StudentID + "_rotX"), PlayerPrefs.GetFloat("Profile_" + SaveProfile + "_Slot_" + SaveSlot + "Student_" + Student.StudentID + "_rotY"), PlayerPrefs.GetFloat("Profile_" + SaveProfile + "_Slot_" + SaveSlot + "Student_" + Student.StudentID + "_rotZ"));
		}
	}
}
