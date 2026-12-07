using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

internal static class SaveAndFrameRateTests
{
    private static void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
    }

    private static void Reject(Action action)
    {
        try { action(); }
        catch (InvalidDataException) { return; }
        catch (IOException) { return; }
        catch (Newtonsoft.Json.JsonException) { return; }
        throw new Exception("Invalid or failed save operation was accepted.");
    }

    private static SaveSlotData Snapshot(float time)
    {
        var slot = new SaveSlotData
        {
            Time = time,
            Weekday = 5,
            PlayerPosition = new[] { 1f, 2f, 3f },
            PlayerRotation = new[] { 0f, 90f, 0f }
        };
        slot.Doors[12] = true;
        slot.Students.Add(1, new SaveSlotData.StudentRecord
        {
            State = "{\"StudentID\":1,\"Routine\":true,\"Target\":{\"instanceID\":27}}",
            Position = new[] { 4f, 5f, 6f },
            Rotation = new[] { 0f, 45f, 0f }
        });
        return slot;
    }

    private static void TestSlots(string directory)
    {
        string original = Snapshot(540).Commit(directory);
        File.WriteAllText(Path.Combine(directory, "slot-abandoned.tmp"), "incomplete");
        Check(SaveSlotData.Latest(directory) == original, "Interrupted staging hid the committed slot.");

        // Reserve the next generation name as a directory to force publication to fail.
        long future = DateTime.UtcNow.AddDays(1).Ticks;
        string previous = Path.Combine(directory, $"slot-{future:D19}.sav");
        File.Move(original, previous);
        string blocked = Path.Combine(directory, $"slot-{future + 1:D19}.sav");
        Directory.CreateDirectory(blocked);
        Reject(() => Snapshot(600).Commit(directory));
        Check(SaveSlotData.Latest(directory) == previous && SaveSlotData.Read(previous).Time == 540,
            "Failed publication replaced the previous slot.");
        Directory.Delete(blocked);

        string newer = Snapshot(600).Commit(directory);
        var loaded = SaveSlotData.Read(newer);
        Check(SaveSlotData.Latest(directory) == newer && File.Exists(previous) &&
            loaded.Time == 600 && loaded.Weekday == 5 && loaded.Doors[12] && loaded.PlayerRotation[1] == 90,
            "The committed slot did not round trip.");
        Check(!loaded.Students[1].State.Contains("instanceID"), "A session-local object reference survived.");

        var broken = Snapshot(600);
        broken.Students.Add(2, new SaveSlotData.StudentRecord
        {
            State = "{\"StudentID\":2,",
            Position = new float[3],
            Rotation = new float[3]
        });
        Reject(() => broken.Commit(directory));
        broken.Students[2].State = "{\"StudentID\":1,\"Routine\":true}";
        Reject(() => broken.Commit(directory));
        broken.Students[2].State = "{\"StudentID\":2,\"Routine\":true}";
        broken.PlayerPosition[0] = float.NaN;
        Reject(() => broken.Commit(directory));
        Check(SaveSlotData.Latest(directory) == newer, "Validation failure published a generation.");
        File.AppendAllText(newer, "torn");
        Reject(() => SaveSlotData.Read(newer));
        Check(SaveSlotData.Read(previous).Time == 540, "The preceding generation was lost.");
    }

    private static void TestLegacySlot(string directory)
    {
        Application.isMobilePlatform = true;
        Application.persistentDataPath = directory;
        string folder = SaveLoadScript.SlotDirectory(1, 2);
        Directory.CreateDirectory(folder);
        const string prefix = "Profile_1_Slot_2";
        PlayerPrefs.SetString(prefix + "_DateTime", "Legacy date");
        PlayerPrefs.SetInt(prefix + "_Weekday", 4);
        PlayerPrefs.SetFloat(prefix + "_Time", 500);
        PlayerPrefs.SetInt(prefix + "_Door12_Open", 1);
        foreach (string vector in new[] { "_YanderePos", "_YandereRot", "Student_1_pos", "Student_1_rot" })
            foreach (char axis in "XYZ") PlayerPrefs.SetFloat(prefix + vector + axis, 9);
        string record = Path.Combine(folder, "Student_1_Data.txt");
        File.WriteAllText(record, "{\"StudentID\":1,\"Routine\":true}");
        var slot = SaveLoadScript.ReadSlot(1, 2, 20);
        Check(slot.Time == 500 && slot.Weekday == 4 && slot.Doors[12] && slot.Students[1].Rotation[1] == 9,
            "Legacy slot keys were not decoded.");
        PlayerPrefs.SetFloat(prefix + "Student_2_posX", 0);
        Reject(() => SaveLoadScript.ReadSlot(1, 2, 20));
        Check(File.Exists(record), "Rejecting a legacy slot altered the source file.");
    }

    private static void TestFrameRate()
    {
        Application.isMobilePlatform = true;
        OptionGlobals.FPSIndex = 3;
        FrameRateSettings.Apply();
        Check(Application.targetFrameRate == 120, "Legacy profile cap did not migrate.");
        PlayerPrefs.SetInt("Mobile.Cap", 2);
        FrameRateSettings.Apply();
        Check(Application.targetFrameRate == 90, "Existing mobile cap lost precedence.");
        FrameRateSettings.Step(1);
        FrameRateSettings.Apply();
        Check(FrameRateSettings.MobileIndex == 3 && Application.targetFrameRate == 120,
            "Changing the original menu was overwritten by a settings reapply.");
        FrameRateSettings.SetMobile(4, true);
        FrameRateSettings.Step(-1);
        FrameRateSettings.ApplySequenceCap(60);
        Check(FrameRateSettings.MobileIndex == 3 && Application.targetFrameRate == 30,
            "Menu or scene cap bypassed battery saver.");
        FrameRateSettings.SetMobile(4, false);
        Check(Application.targetFrameRate == 144, "Display cap did not resume.");
        Application.isMobilePlatform = false;
        OptionGlobals.FPSIndex = 2;
        FrameRateSettings.Apply();
        Check(Application.targetFrameRate == 60, "Mobile cap affected desktop.");
    }

    public static void Main(string[] args)
    {
        TestSlots(args[0]);
        TestLegacySlot(args[0]);
        TestFrameRate();
        Console.WriteLine("Slot transaction, validation and FPS tests passed.");
    }
}

// These stand in for Unity's preference store and display APIs. The tests compile the
// production storage and FPS classes without starting Unity.
internal static class OptionGlobals { public static int FPSIndex; }

public class StudentScript { public int StudentID; }

namespace UnityEngine
{
    public class MonoBehaviour
    {
        protected readonly Transform transform = new Transform();
        protected static void Destroy(object value) { }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) => (this.x, this.y, this.z) = (x, y, z);
    }

    public class Transform
    {
        public Vector3 position, eulerAngles;
        public void SetPositionAndRotation(Vector3 position, Quaternion rotation) { }
    }

    public struct Quaternion
    {
        public static Quaternion Euler(Vector3 rotation) => default;
    }

    internal class GameObject
    {
        public GameObject(string name) { }
        public void SetActive(bool active) { }
        public T AddComponent<T>() where T : new() => new T();
    }

    internal static class JsonUtility
    {
        public static string ToJson(object value) => throw new NotSupportedException();
        public static void FromJsonOverwrite(string json, StudentScript student) =>
            student.StudentID = (int)Newtonsoft.Json.Linq.JObject.Parse(json)["StudentID"];
    }

    internal static class Application
    {
        public static bool isMobilePlatform;
        public static int targetFrameRate;
        public static string persistentDataPath;
        public static string streamingAssetsPath => throw new NotSupportedException();
    }

    internal static class PlayerPrefs
    {
        private static readonly Dictionary<string, int> Values = new Dictionary<string, int>();
        private static readonly Dictionary<string, string> Strings = new Dictionary<string, string>();
        private static readonly Dictionary<string, float> Floats = new Dictionary<string, float>();
        public static bool HasKey(string key) => Values.ContainsKey(key) || Floats.ContainsKey(key) || Strings.ContainsKey(key);
        public static void SetFloat(string key, float value) => Floats[key] = value;
        public static float GetFloat(string key, float fallback) => Floats.TryGetValue(key, out float value) ? value : fallback;
        public static void SetString(string key, string value) => Strings[key] = value;
        public static string GetString(string key) => Strings.TryGetValue(key, out string value) ? value : "";
        public static int GetInt(string key) => Values.TryGetValue(key, out int value) ? value : 0;
        public static void SetInt(string key, int value) => Values[key] = value;
        public static void Save() { }
    }

    internal static class Screen
    {
        public static (double value, int unused) currentRatio = (144, 0);
        public static ((double value, int unused) refreshRateRatio, int unused) currentResolution => (currentRatio, 0);
    }

    internal static class Mathf
    {
        public static int Clamp(int value, int min, int max) => Math.Clamp(value, min, max);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int RoundToInt(float value) => (int)Math.Round(value);
    }
}
