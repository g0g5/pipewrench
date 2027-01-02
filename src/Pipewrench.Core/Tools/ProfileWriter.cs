using Tomlyn;

namespace Pipewrench.Tools;

public sealed partial class ProfileStore
{
    private readonly Store store;
    private readonly string path;

    private ProfileStore(string path)
    {
        this.path = path;
        store = Store.Load(path);
    }

    public static ProfileStore Load(string? path = null) => new(Path.GetFullPath(path ?? Store.FileName));

    public IReadOnlyDictionary<string, Profile> Profiles => store.Profiles;

    public void Set(Profile profile)
    {
        profile.Validate();
        store.Profiles[profile.Id] = profile;
    }

    public bool Remove(string id) => store.Profiles.Remove(id);

    public void Save(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        store.Validate();
        var toml = TomlSerializer.Serialize(store, ProfileToml.Default.Store);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + "." + Path.GetRandomFileName();
        try
        {
            File.WriteAllText(temp, toml);
            // Serialize only the compare-and-replace, never a form or stdin read.
            using var mutex = new Mutex("Pipewrench.Profiles", new NamedWaitHandleOptions
            {
                CurrentUserOnly = true,
                CurrentSessionOnly = false
            });
            try
            {
                if (token.CanBeCanceled)
                {
                    if (WaitHandle.WaitAny([mutex, token.WaitHandle]) == 1)
                        throw new OperationCanceledException(token);
                }
                else mutex.WaitOne();
            }
            catch (AbandonedMutexException) { /* Ownership transferred; compare against disk below. */ }
            try
            {
                token.ThrowIfCancellationRequested();
                if (Store.ReadToml(path) != store.LoadedToml)
                    throw new IOException("Conflict: profiles.toml changed in another process. Retry the command.");
                File.Move(temp, path, overwrite: true);
                store.LoadedToml = toml;
            }
            finally { mutex.ReleaseMutex(); }
        }
        finally { File.Delete(temp); }
    }
}
