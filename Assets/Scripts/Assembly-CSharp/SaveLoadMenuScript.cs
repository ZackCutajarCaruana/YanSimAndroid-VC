using System;
using System.Collections;
using System.IO;
using UnityEngine.Networking;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveLoadMenuScript : MonoBehaviour
{
	public StudentManagerScript StudentManager;

	public InputManagerScript InputManager;

	public PauseScreenScript PauseScreen;

	public GameObject ConfirmWindow;

	public ClockScript Clock;

	public UILabel AreYouSureLabel;

	public UILabel Header;

	public UITexture[] Thumbnails;

	private readonly Texture2D[] loadedThumbnails = new Texture2D[11];

	private void OnDestroy()
	{
		foreach (Texture2D thumbnail in loadedThumbnails)
		{
			if (thumbnail != null) Destroy(thumbnail);
		}
	}

	public UILabel[] DataLabels;

	public Transform Highlight;

	public Camera UICamera;

	public bool GrabScreenshot;

	public bool Loading;

	public bool Saving;

	public int Profile;

	public int Row = 1;

	public int Column = 1;

	public int Selected = 1;

	public void Start()
	{
		if (GameGlobals.Profile == 0)
		{
			GameGlobals.Profile = 1;
		}
		Profile = GameGlobals.Profile;
		ConfirmWindow.SetActive(false);
	}

	public void Update()
	{
		if (!GrabScreenshot && !ConfirmWindow.activeInHierarchy)
		{
			if (InputManager.TappedUp)
			{
				Row--;
				UpdateHighlight();
			}
			else if (InputManager.TappedDown)
			{
				Row++;
				UpdateHighlight();
			}
			if (InputManager.TappedLeft)
			{
				Column--;
				UpdateHighlight();
			}
			else if (InputManager.TappedRight)
			{
				Column++;
				UpdateHighlight();
			}
		}
		if (GrabScreenshot)
		{
			if (GameGlobals.Profile == 0)
			{
				GameGlobals.Profile = 1;
				Profile = 1;
			}
			PauseScreen.ScreenBlur.enabled = true;
			UICamera.enabled = true;
			try
			{
				StudentManager.Save();
			}
			catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
			{
				Debug.LogError("Could not save this slot: " + exception.Message);
				GrabScreenshot = false;
				return;
			}
			PlayerPrefs.SetString("Profile_" + Profile + "_Slot_" + Selected + "_DateTime", DateTime.Now.ToString());
			StartCoroutine(GetThumbnails());
			PlayerPrefs.SetFloat("Profile_" + Profile + "_Slot_" + Selected + "_YanderePosX", PauseScreen.Yandere.transform.position.x);
			PlayerPrefs.SetFloat("Profile_" + Profile + "_Slot_" + Selected + "_YanderePosY", PauseScreen.Yandere.transform.position.y);
			PlayerPrefs.SetFloat("Profile_" + Profile + "_Slot_" + Selected + "_YanderePosZ", PauseScreen.Yandere.transform.position.z);
			PlayerPrefs.SetFloat("Profile_" + Profile + "_Slot_" + Selected + "_YandereRotX", PauseScreen.Yandere.transform.eulerAngles.x);
			PlayerPrefs.SetFloat("Profile_" + Profile + "_Slot_" + Selected + "_YandereRotY", PauseScreen.Yandere.transform.eulerAngles.y);
			PlayerPrefs.SetFloat("Profile_" + Profile + "_Slot_" + Selected + "_YandereRotZ", PauseScreen.Yandere.transform.eulerAngles.z);
			PlayerPrefs.SetFloat("Profile_" + Profile + "_Slot_" + Selected + "_Time", Clock.PresentTime);
			if (DateGlobals.Weekday == DayOfWeek.Monday)
			{
				PlayerPrefs.SetInt("Profile_" + Profile + "_Slot_" + Selected + "_Weekday", 1);
			}
			else if (DateGlobals.Weekday == DayOfWeek.Tuesday)
			{
				PlayerPrefs.SetInt("Profile_" + Profile + "_Slot_" + Selected + "_Weekday", 2);
			}
			else if (DateGlobals.Weekday == DayOfWeek.Wednesday)
			{
				PlayerPrefs.SetInt("Profile_" + Profile + "_Slot_" + Selected + "_Weekday", 3);
			}
			else if (DateGlobals.Weekday == DayOfWeek.Thursday)
			{
				PlayerPrefs.SetInt("Profile_" + Profile + "_Slot_" + Selected + "_Weekday", 4);
			}
			else if (DateGlobals.Weekday == DayOfWeek.Friday)
			{
				PlayerPrefs.SetInt("Profile_" + Profile + "_Slot_" + Selected + "_Weekday", 5);
			}
			PlayerPrefs.Save();
			GrabScreenshot = false;
		}
		if (Input.GetButtonDown("A"))
		{
			if (Loading)
			{
				if (DataLabels[Selected].text != "No Data")
				{
					if (!ConfirmWindow.activeInHierarchy)
					{
						AreYouSureLabel.text = "Are you sure you'd like to load?";
						ConfirmWindow.SetActive(true);
					}
					else if (DataLabels[Selected].text != "No Data")
					{
						PlayerPrefs.SetInt("LoadingSave", 1);
						PlayerPrefs.SetInt("SaveSlot", Selected);
						SceneManager.LoadScene("LoadingScene");
					}
				}
			}
			else if (Saving)
			{
				if (!ConfirmWindow.activeInHierarchy)
				{
					AreYouSureLabel.text = "Are you sure you'd like to save?";
					ConfirmWindow.SetActive(true);
				}
				else
				{
					ConfirmWindow.SetActive(false);
					PlayerPrefs.SetInt("SaveSlot", Selected);
					if (GameGlobals.Profile == 0) GameGlobals.Profile = 1;
					Profile = GameGlobals.Profile;
					string folder = SaveLoadScript.SlotDirectory(Profile, Selected);
					try
					{
						Directory.CreateDirectory(folder);
						// Unity appends screenshot names to persistentDataPath on mobile.
						string captureFolder = Application.isMobilePlatform
							? SaveLoadScript.RelativeSlotDirectory(Profile, Selected) : folder;
						ScreenCapture.CaptureScreenshot(Path.Combine(captureFolder, "Thumbnail.png"));
					}
					catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
					{
						Debug.LogWarning("Could not capture save thumbnail: " + exception.Message);
					}
					PauseScreen.ScreenBlur.enabled = false;
					UICamera.enabled = false;
					GrabScreenshot = true;
				}
			}
		}
		if (Loading && Input.GetButtonDown("X") && DataLabels[Selected].text != "No Data")
		{
			PlayerPrefs.SetInt("SaveSlot", Selected);
			StudentManager.Load();
			if (PlayerPrefs.GetInt("Profile_" + Profile + "_Slot_" + Selected + "_Weekday") == 1)
			{
				DateGlobals.Weekday = DayOfWeek.Monday;
			}
			else if (PlayerPrefs.GetInt("Profile_" + Profile + "_Slot_" + Selected + "_Weekday") == 2)
			{
				DateGlobals.Weekday = DayOfWeek.Tuesday;
			}
			else if (PlayerPrefs.GetInt("Profile_" + Profile + "_Slot_" + Selected + "_Weekday") == 3)
			{
				DateGlobals.Weekday = DayOfWeek.Wednesday;
			}
			else if (PlayerPrefs.GetInt("Profile_" + Profile + "_Slot_" + Selected + "_Weekday") == 4)
			{
				DateGlobals.Weekday = DayOfWeek.Thursday;
			}
			else if (PlayerPrefs.GetInt("Profile_" + Profile + "_Slot_" + Selected + "_Weekday") == 5)
			{
				DateGlobals.Weekday = DayOfWeek.Friday;
			}
			Clock.PresentTime = PlayerPrefs.GetFloat("Profile_" + Profile + "_Slot_" + Selected + "_Time", Clock.PresentTime);
			Clock.DayLabel.text = Clock.GetWeekdayText(DateGlobals.Weekday);
			PauseScreen.MainMenu.SetActive(true);
			PauseScreen.Sideways = false;
			PauseScreen.PressedB = true;
			base.gameObject.SetActive(false);
			PauseScreen.ExitPhone();
		}
		if (Input.GetButtonDown("B"))
		{
			if (ConfirmWindow.activeInHierarchy)
			{
				ConfirmWindow.SetActive(false);
				return;
			}
			PauseScreen.MainMenu.SetActive(true);
			PauseScreen.Sideways = false;
			PauseScreen.PressedB = true;
			base.gameObject.SetActive(false);
			PauseScreen.PromptBar.ClearButtons();
			PauseScreen.PromptBar.Label[0].text = "Accept";
			PauseScreen.PromptBar.Label[1].text = "Exit";
			PauseScreen.PromptBar.Label[4].text = "Choose";
			PauseScreen.PromptBar.UpdateButtons();
			PauseScreen.PromptBar.Show = true;
		}
	}

	public IEnumerator GetThumbnails()
	{
		for (int ID = 1; ID < 11; ID++)
		{
			if (PlayerPrefs.GetString("Profile_" + Profile + "_Slot_" + ID + "_DateTime") != string.Empty)
			{
				DataLabels[ID].text = PlayerPrefs.GetString("Profile_" + Profile + "_Slot_" + ID + "_DateTime");
				string path = Path.Combine(SaveLoadScript.SlotDirectory(Profile, ID), "Thumbnail.png");
				if (!File.Exists(path))
				{
					ClearThumbnail(ID);
					continue;
				}
				using (var request = UnityWebRequestTexture.GetTexture(new Uri(path).AbsoluteUri, true))
				{
					yield return request.SendWebRequest();
					if (request.result == UnityWebRequest.Result.Success)
					{
						ClearThumbnail(ID);
						loadedThumbnails[ID] = DownloadHandlerTexture.GetContent(request);
						Thumbnails[ID].mainTexture = loadedThumbnails[ID];
					}
					else ClearThumbnail(ID);
				}
			}
			else
			{
				DataLabels[ID].text = "No Data";
				ClearThumbnail(ID);
			}
		}
	}

	private void ClearThumbnail(int slot)
	{
		Thumbnails[slot].mainTexture = null;
		if (loadedThumbnails[slot] != null)
		{
			Destroy(loadedThumbnails[slot]);
			loadedThumbnails[slot] = null;
		}
	}

	public void UpdateHighlight()
	{
		if (Row < 1)
		{
			Row = 2;
		}
		else if (Row > 2)
		{
			Row = 1;
		}
		if (Column < 1)
		{
			Column = 5;
		}
		else if (Column > 5)
		{
			Column = 1;
		}
		Highlight.localPosition = new Vector3(-510 + 170 * Column, 313 - 226 * Row, Highlight.localPosition.z);
		Selected = Column + (Row - 1) * 5;
	}
}
