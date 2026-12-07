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

	private bool showingError;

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
		if (showingError && ConfirmWindow.activeInHierarchy)
		{
			if (Input.GetButtonDown("A") || Input.GetButtonDown("B"))
			{
				showingError = false;
				ConfirmWindow.SetActive(false);
			}
			return;
		}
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
			PauseScreen.ScreenBlur.enabled = true;
			UICamera.enabled = true;
			GrabScreenshot = false;
			StartCoroutine(GetThumbnails());
			return;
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
						if (!TryReadSlot(out var data)) return;
						SaveLoadScript.PendingLoad = data;
						SceneManager.LoadScene("LoadingScene");
						return;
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
					SaveSelectedSlot();
					return;
				}
			}
		}
		if (Loading && Input.GetButtonDown("X") && DataLabels[Selected].text != "No Data")
		{
			if (!TryReadSlot(out var data)) return;
			StudentManager.ApplySaveSlot(data);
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

	private bool TryReadSlot(out SaveSlotData data)
	{
		try
		{
			data = SaveLoadScript.ReadSlot(Profile, Selected, StudentManager.Doors.Length);
			return true;
		}
		catch (Exception exception) when (IsSlotError(exception))
		{
			ShowSlotError("This slot could not be loaded.", exception);
			data = null;
			return false;
		}
	}

	private void SaveSelectedSlot()
	{
		string folder = SaveLoadScript.SlotDirectory(Profile, Selected);
		string path;
		try
		{
			path = StudentManager.CaptureSaveSlot().Commit(folder);
		}
		catch (Exception exception) when (IsSlotError(exception))
		{
			ShowSlotError("Save failed. The previous save was kept.", exception);
			return;
		}

		PauseScreen.ScreenBlur.enabled = false;
		UICamera.enabled = false;
		GrabScreenshot = true;
		try
		{
			// Unity appends screenshot names to persistentDataPath on mobile.
			string captureFolder = Application.isMobilePlatform
				? SaveLoadScript.RelativeSlotDirectory(Profile, Selected) : folder;
			ScreenCapture.CaptureScreenshot(Path.Combine(captureFolder, SaveSlotData.ThumbnailName(path)));
		}
		catch (Exception exception) when (IsSlotError(exception))
		{
			Debug.LogWarning("Could not capture save thumbnail: " + exception.Message);
		}
	}

	private static bool IsSlotError(Exception exception) => exception is IOException || exception is InvalidDataException ||
		exception is UnauthorizedAccessException || exception is ArgumentException ||
		exception is OverflowException || exception is Newtonsoft.Json.JsonException;

	private void ShowSlotError(string message, Exception exception)
	{
		Debug.LogError(message + " " + exception.Message);
		AreYouSureLabel.text = message;
		showingError = true;
		ConfirmWindow.SetActive(true);
	}

	public IEnumerator GetThumbnails()
	{
		for (int ID = 1; ID < 11; ID++)
		{
			string folder = SaveLoadScript.SlotDirectory(Profile, ID);
			string latest = null;
			try { latest = SaveSlotData.Latest(folder); }
			catch (Exception exception) when (IsSlotError(exception))
			{
				Debug.LogWarning("Could not list save slot: " + exception.Message);
			}
			string date = latest == null ? PlayerPrefs.GetString(SaveLoadScript.LegacyPrefix(Profile, ID) + "_DateTime")
				: SaveSlotData.SavedAt(latest).ToString();
			if (!string.IsNullOrEmpty(date))
			{
				DataLabels[ID].text = date;
				string path = Path.Combine(folder, latest == null ? "Thumbnail.png" : SaveSlotData.ThumbnailName(latest));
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
