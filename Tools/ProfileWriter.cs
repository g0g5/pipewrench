using Tomlyn;

namespace Pipewrench.Tools;

internal static class ProfileWriter
{
    public static void Save(this Store store)
    {
        var toml = TomlSerializer.Serialize(store, ProfileToml.Default.Store);
        Directory.CreateDirectory(Path.GetDirectoryName(Store.FileName)!);
        var temp = Store.FileName + "." + Path.GetRandomFileName();
        try
        {
            File.WriteAllText(temp, toml);
            // Serialize only the compare-and-replace, never a form or stdin read.
            using var mutex = new Mutex("Pipewrench.Profiles", new NamedWaitHandleOptions
            {
                CurrentUserOnly = true,
                CurrentSessionOnly = false
            });
            try { mutex.WaitOne(); }
            catch (AbandonedMutexException) { /* Ownership transferred; compare against disk below. */ }
            try
            {
                if (Store.ReadToml() != store.LoadedToml)
                    throw new IOException("Conflict: profiles.toml changed in another process. Retry the command.");
                File.Move(temp, Store.FileName, overwrite: true);
                store.LoadedToml = toml;
            }
            finally { mutex.ReleaseMutex(); }
        }
        finally { File.Delete(temp); }
    }
}
