namespace Flared;

public record Change(string Key, string Original, string Target, DateTime Date, string Result = "Pending", bool Temporary = false, DateTime? Updated = null);
public sealed class Recovery(string path)
{
    public List<Change> History { get; private set; } = ReadHistory(path);
    static List<Change> ReadHistory(string path)
    {
        if (!File.Exists(path) && !File.Exists(path + ".bak")) return [];
        try { return Store.Read<List<Change>>(path, Validate); }
        catch when (File.Exists(path + ".bak"))
        {
            var saved = Store.Read<List<Change>>(path + ".bak", Validate);
            if (File.Exists(path))
                File.Move(path, path + ".bad-" + DateTime.UtcNow.Ticks);
            Store.Save(path, saved);
            return saved;
        }
    }
    static void Validate(List<Change> items)
    {
        if (items.Any(i => i.Key == null || i.Original == null || i.Target == null || i.Result == null))
            throw new InvalidDataException();
    }
    public void Import(string source)
    {
        if (Active.Any())
            throw new InvalidOperationException("Restore pending changes first.");
        var items = Store.Read<List<Change>>(source, Validate);
        // Imported histories never trigger unattended writes.
        History = items.Select(i => i with { Temporary = false }).ToList();
        Store.Save(path, History);
    }
    public IEnumerable<Change> Active => History.Where(x => x.Result is not ("Restored" or "Expired"));
    public void Apply(string key, string target, Func<string> read, Action<string> set, bool temporary = false)
    {
        if (Active.Any(i => i.Key == key))
            throw new InvalidOperationException("Restore the previous change first.");
        var original = read();
        if (original == target)
            throw new InvalidOperationException("Already selected.");
        var change = new Change(key, original, target, DateTime.Now, Temporary: temporary);
        History.Add(change);
        try { Store.Save(path, History); }
        catch { History.Remove(change); throw; }
        Run(change, target, read, set, "Verified");
    }
    public void Restore(Change change, Func<string> read, Action<string> set)
    {
        var live = read();
        if (live != change.Original && live != change.Target)
            throw new IOException("Changed outside Flared. Original value preserved in history.");
        Run(change, change.Original, read, set, "Restored");
    }
    public void Expire(Change change)
    {
        if (!change.Key.StartsWith("Priority/"))
            throw new InvalidOperationException();
        History[History.IndexOf(change)] = change with { Result = "Expired", Updated = DateTime.Now };
        Store.Save(path, History);
    }
    void Run(Change change, string value, Func<string> read, Action<string> set, string status)
    {
        var index = History.IndexOf(change);
        if (index < 0)
            throw new InvalidOperationException();
        try
        {
            var current = read();
            if (current != value && current != (status == "Restored" ? change.Target : change.Original))
                throw new IOException("Changed outside Flared. No write attempted.");
            if (current != value)
                set(value);
            if (read() != value)
                throw new IOException("Verification failed. Check Windows Settings.");
            History[index] = change with
            {
                Result = status, Updated = DateTime.Now
            };
        }
        catch (Exception e) { History[index] = change with { Result = "Failed: " + e.Message, Updated = DateTime.Now }; throw; }
        finally { Store.Save(path, History); }
    }
}
