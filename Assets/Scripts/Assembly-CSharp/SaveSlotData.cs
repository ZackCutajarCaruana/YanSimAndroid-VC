using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

internal sealed class SaveSlotData
{
    [JsonProperty(Required = Required.Always)] public int Version = 1;
    [JsonProperty(Required = Required.Always)] public float[] PlayerPosition;
    [JsonProperty(Required = Required.Always)] public float[] PlayerRotation;
    [JsonProperty(Required = Required.Always)] public float Time;
    [JsonProperty(Required = Required.Always)] public int Weekday;
    [JsonProperty(Required = Required.Always)] public Dictionary<int, StudentRecord> Students = new Dictionary<int, StudentRecord>();
    [JsonProperty(Required = Required.Always)] public Dictionary<int, bool> Doors = new Dictionary<int, bool>();

    internal sealed class StudentRecord
    {
        [JsonProperty(Required = Required.Always)] public string State;
        [JsonProperty(Required = Required.Always)] public float[] Position;
        [JsonProperty(Required = Required.Always)] public float[] Rotation;
    }

    private static string[] Generations(string folder)
    {
        if (!Directory.Exists(folder)) return Array.Empty<string>();
        return Directory.GetFiles(folder, "slot-*.sav")
            .Where(path => TryGetTicks(path, out _)).OrderByDescending(path => path, StringComparer.Ordinal).ToArray();
    }

    internal static string Latest(string folder) => Generations(folder).FirstOrDefault();

    private static bool TryGetTicks(string path, out long ticks)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        ticks = 0;
        return name.Length == 24 && long.TryParse(name.Substring(5), NumberStyles.None,
            CultureInfo.InvariantCulture, out ticks) && ticks > 0 && ticks < DateTime.MaxValue.Ticks;
    }

    internal static DateTime SavedAt(string path)
    {
        TryGetTicks(path, out long ticks);
        return new DateTime(ticks, DateTimeKind.Utc).ToLocalTime();
    }

    internal static string ThumbnailName(string path) => Path.GetFileNameWithoutExtension(path) + ".png";

    internal string Commit(string folder)
    {
        Validate();
        Directory.CreateDirectory(folder);
        string[] previous = Generations(folder);
        long ticks = DateTime.UtcNow.Ticks;
        if (previous.Length > 0 && TryGetTicks(previous[0], out long last))
            ticks = Math.Max(ticks, last + 1);
        string destination = Path.Combine(folder, "slot-" + ticks.ToString("D19", CultureInfo.InvariantCulture) + ".sav");
        string temporary = Path.Combine(folder, "slot-" + Guid.NewGuid().ToString("N") + ".tmp");
        string payload = JsonConvert.SerializeObject(this);
        byte[] bytes = Encoding.UTF8.GetBytes(Digest(payload) + "\n" + payload);
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            // Publish to a new name in the same directory. Readers only see committed .sav files.
            File.Move(temporary, destination);
        }
        finally
        {
            DeleteIfPossible(temporary);
        }

        // Keep one previous generation. Cleanup cannot turn a committed save into a failure.
        for (int i = 1; i < previous.Length; i++)
        {
            DeleteIfPossible(previous[i]);
            DeleteIfPossible(Path.Combine(folder, ThumbnailName(previous[i])));
        }
        return destination;
    }

    private static void DeleteIfPossible(string path)
    {
        try { File.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    internal static SaveSlotData Read(string path)
    {
        string file = File.ReadAllText(path);
        int newline = file.IndexOf('\n');
        if (newline != 44) throw new InvalidDataException("Save header is incomplete.");
        string payload = file.Substring(newline + 1);
        if (!string.Equals(file.Substring(0, newline), Digest(payload), StringComparison.Ordinal))
            throw new InvalidDataException("Save integrity check failed.");
        var result = JsonConvert.DeserializeObject<SaveSlotData>(payload);
        if (result == null) throw new InvalidDataException("Save data is empty.");
        result.Validate();
        return result;
    }

    private static string Digest(string payload)
    {
        using (var hash = SHA256.Create())
            return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)));
    }

    internal void Validate()
    {
        if (Version != 1 || !Finite(Time) || Weekday < 0 || Weekday > 6 ||
            !ValidVector(PlayerPosition) || !ValidVector(PlayerRotation) || Students == null || Students.Count == 0 || Doors == null)
            throw new InvalidDataException("Save metadata is invalid or unsupported.");
        foreach (var entry in Students)
        {
            StudentRecord student = entry.Value;
            if (entry.Key < 1 || student == null || !ValidVector(student.Position) || !ValidVector(student.Rotation))
                throw new InvalidDataException("Invalid student transform.");
            student.State = ValidateStudent(student.State, entry.Key);
        }
    }

    private static bool ValidVector(float[] value) => value != null && value.Length == 3 && value.All(Finite);

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    private static string ValidateStudent(string json, int id)
    {
        if (string.IsNullOrEmpty(json)) throw new InvalidDataException("Student record is empty.");
        using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
        {
            var state = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (reader.Read() || state["StudentID"]?.Type != JTokenType.Integer || (int)state["StudentID"] != id)
                throw new InvalidDataException("Student record identity does not match the slot.");
            // Unity object instance IDs belong to the session that wrote the save.
            // Keep the destination scene's references, including arrays of references.
            foreach (var property in state.Properties().ToArray())
                if (ContainsObjectReference(property.Value)) property.Remove();
            if (state.Count < 2) throw new InvalidDataException("Student record is incomplete.");
            return state.ToString(Formatting.None);
        }
    }

    private static bool ContainsObjectReference(JToken value) =>
        (value is JObject obj && obj.Property("instanceID") != null) || value.Children().Any(ContainsObjectReference);
}
