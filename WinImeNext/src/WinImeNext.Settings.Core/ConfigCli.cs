using System;
using System.IO;
using System.Linq;

namespace WinImeNext.Settings.Core
{
    public static class ConfigCli
    {
        public static int Run(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("Usage: <write|read|migrate|install-bridge|themes> [rime-directory]");
                return 2;
            }
            try
            {
                var store = new WeaselConfigStore(args.Length > 1 ? args[1] : null);
                switch (args[0])
                {
                    case "write":
                        var path = store.Save(new CandidateStyle());
                        Console.WriteLine($"written={path}");
                        Console.WriteLine($"backupExists={File.Exists(store.BackupPath)}");
                        return 0;
                    case "read":
                        var loaded = store.Load();
                        if (loaded == null)
                        {
                            Console.WriteLine("missing");
                            return 1;
                        }
                        Console.WriteLine($"scheme={loaded.ColorSchemeName}");
                        Console.WriteLine($"font={loaded.FontFace}");
                        Console.WriteLine($"horizontal={loaded.Horizontal}");
                        Console.WriteLine($"radius={loaded.CornerRadius}");
                        return 0;
                    case "migrate":
                        var existing = store.Load();
                        if (existing == null)
                        {
                            Console.WriteLine("missing");
                            return 1;
                        }
                        var migratedPath = store.Save(existing);
                        Console.WriteLine($"migrated={migratedPath}");
                        Console.WriteLine($"backupExists={File.Exists(store.BackupPath)}");
                        return 0;
                    case "install-bridge":
                        Console.WriteLine($"bridge={store.InstallModeBridge()}");
                        Console.WriteLine($"gloss={RimeEnglishGloss.Install(store.RimeDirectory)}");
                        return 0;
                    case "themes":
                        Console.WriteLine(string.Join(",", PresetThemes.All.Select(x => x.Id)));
                        return 0;
                    case "schema-order":
                        var rimeDirectory = args.Length > 1
                            ? args[1]
                            : store.RimeDirectory;
                        var schemas = RimeSchemaCatalog.Discover(rimeDirectory)
                            .Where(schema => File.Exists(Path.Combine(
                                rimeDirectory, schema.Id + ".schema.yaml")))
                            .ToList();
                        var selected = RimeSchemaPreferences.LoadSelected(
                            rimeDirectory, schemas) ?? "rime_ice";
                        var ordered = RimeSchemaPreferences.BuildInstallList(
                            selected,
                            RimeSchemaPreferences.ReadEnabled(
                                File.Exists(RimeSchemaPreferences.DefaultCustomPath(rimeDirectory))
                                    ? File.ReadAllText(
                                        RimeSchemaPreferences.DefaultCustomPath(rimeDirectory))
                                    : string.Empty),
                            schemas.Select(schema => schema.Id),
                            RimeSchemaPreferences.PreferredOrder(
                                schemas.Select(schema => schema.Id)));
                        var saved = RimeSchemaPreferences.SaveInstallList(
                            rimeDirectory, selected, ordered);
                        Console.WriteLine("selected=" + selected);
                        Console.WriteLine("schema_order=" + string.Join(",", saved));
                        return 0;
                    default:
                        Console.WriteLine("unknown command");
                        return 2;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.ToString());
                return 1;
            }
        }
    }
}
