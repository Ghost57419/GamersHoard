using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Runtime.InteropServices.WindowsRuntime;


namespace SeniorDesignProject
{
    public class DataIntegration
    {
        // ===============================================================
        // Section: Class Variables
        // ===============================================================

        // Source directory locations.
        private readonly string steamDataDirectory;
        private readonly string gameStopDataDirectory;
        private readonly string RAWGDataDirectory;

        // Integrated data directory locations.
        private readonly string integratedDataDirectory;
        private readonly string gamesDirectory;
        private readonly string catalogFilePath;
        private readonly string progressFilePath;

        // Prevent multiple integration operations from running simultaneously.
        private readonly SemaphoreSlim integrationGate = new SemaphoreSlim(1, 1);

        // Catalog and progress information currently loaded into memory.
        private GameCatalog catalog;
        private IntegrationProgress progress;

        // Source names used to identify the origin of each JSON file.
        private const string SteamSource = "Steam";
        private const string GameStopSource = "GameStop";
        private const string RAWGSource = "RAWG";


        // ===============================================================
        // Section: Constructor
        // Purpose: Initializes the directories used by DataIntegration.
        // ===============================================================

        public DataIntegration()
        {
            // Locate the project directory.
            DirectoryInfo parentDirectory = Directory.GetParent(
                AppDomain.CurrentDomain.BaseDirectory
            );

            if (parentDirectory == null || parentDirectory.Parent == null)
            {
                throw new DirectoryNotFoundException(
                    "Unable to locate the project data directory."
                );
            }

            string projectDirectory = parentDirectory.Parent.FullName;

            // Locate the Steam data directory.
            steamDataDirectory = Path.Combine(projectDirectory, "SteamData");

            // Locate the GameStop data directory.
            gameStopDataDirectory = Path.Combine(projectDirectory, "GameStopData");

            // Locate the RAWG data directory.
            RAWGDataDirectory = Path.Combine(projectDirectory, "RAWGData");

            // Locate the integrated data directory.
            integratedDataDirectory = Path.Combine(projectDirectory, "GameData");

            // Locate the directory containing individual game JSON files.
            gamesDirectory = Path.Combine(integratedDataDirectory, "Games");

            // Locate the catalog file.
            catalogFilePath = Path.Combine(
                integratedDataDirectory,
                "game_catalog.json"
            );

            // Locate the integration progress file.
            progressFilePath = Path.Combine(
                integratedDataDirectory,
                "integration_progress.json"
            );

            // Create the directories if they do not already exist.
            Directory.CreateDirectory(steamDataDirectory);
            Directory.CreateDirectory(gameStopDataDirectory);
            Directory.CreateDirectory(RAWGDataDirectory);
            Directory.CreateDirectory(integratedDataDirectory);
            Directory.CreateDirectory(gamesDirectory);

            // Load the catalog aand integration progress into memory.
            catalog = LoadCatalog();
            progress = LoadProgress();
        }


        // ===============================================================
        // Section: Normalize Game Name
        // Purpose: Normalizes game names for catalog matching.
        // ===============================================================

        private string NormalizeGameName(string name)
        {
            // Check whether the name is empty.
            if (string.IsNullOrWhiteSpace(name))
            {
                return "";
            }

            // Remove extra whitespace and ignore capitalization.
            return string.Join(
                " ",
                name.Trim().Split(
                    (char[])null,
                    StringSplitOptions.RemoveEmptyEntries
                )
            ).ToLowerInvariant();
        }


        // ===============================================================
        // Section: Source Key
        // Purpose: Creates a unique key for identifying a source file.
        // ===============================================================

        private string SourceKey(string source, string fileName)
        {
            return source + "|" + fileName;
        }


        // ===============================================================
        // Section: Source File Path
        // Purpose: Retrieves the appropriate directory for a source file.
        // ===============================================================

        private string GetSourceFilePath(string source, string fileName)
        {
            if (source == SteamSource)
            {
                return Path.Combine(steamDataDirectory, fileName);
            }

            if (source == GameStopSource)
            {
                return Path.Combine(gameStopDataDirectory, fileName);
            }

            if (source == RAWGSource)
            {
                return Path.Combine(RAWGDataDirectory, fileName);
            }

            throw new InvalidDataException("Unknown source type: " + source);
        }


        // ===============================================================
        // Section: Integrated Game File Path
        // Purpose: Returns the location of an integrated game JSON file.
        // ===============================================================

        public string GetIntegratedGameFilePath(int gameID)
        {
            return Path.Combine(gamesDirectory, gameID + ".json");
        }

        // ===============================================================
        // Section: Read Integrated Game JSON
        // Purpose: Reads an integrated game JSON file using its GameID.
        // ===============================================================

        public T ReadIntegratedGameJson<T>(int gameID)
        {
            // Wait until the integration process is available.
            integrationGate.Wait();

            try
            {
                // Get the integrated game file path.
                string filePath = GetIntegratedGameFilePath(gameID);

                // Check whether the file exists.
                if (!File.Exists(filePath))
                {
                    return default(T);
                }

                using(FileStream stream = File.OpenRead(filePath))
                using(StreamReader textReader = new StreamReader(stream))
                using(JsonTextReader jsonReader = new JsonTextReader(textReader))
                {
                    return JsonSerializer.CreateDefault().Deserialize<T>(jsonReader);
                }
            }
            finally
            {
                // Release the integration lock.
                integrationGate.Release();
            }
        }

        // ===============================================================
        // Section: Write JSON Atomically
        // Purpose: Writes JSON to a temporary file before replacing
        // the existing file.
        // ===============================================================

        private void WriteJsonAtomically(string filePath, object data)
        {
            // Create temporary and backup file paths.
            string temporaryPath = filePath + ".tmp";
            string backupPath = filePath + ".bak";

            // Write the JSON directly to the temporary file.
            using (FileStream stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (StreamWriter textWriter = new StreamWriter(stream))
            using (JsonTextWriter jsonWriter = new JsonTextWriter(textWriter))
            {
                jsonWriter.Formatting = Formatting.Indented;

                JsonSerializer.CreateDefault().Serialize(jsonWriter, data);
            }

            // Check whether the destination file already exists.
            if (File.Exists(filePath))
            {
                // Remove an old backup file if one exists.
                if (File.Exists(backupPath))
                {
                    File.Delete(backupPath);
                }

                // Replace the existing file with the new file.
                File.Replace(temporaryPath, filePath, backupPath);

                // Remove the backup after a successful replacement.
                if (File.Exists(backupPath))
                {
                    File.Delete(backupPath);
                }
            }
            else
            {
                // Move the temporary file into its final location.
                File.Move(temporaryPath, filePath);
            }
        }

        // ===============================================================
        // Section: Read JSON Object
        // Purpose: Parses a JSON file directly from its file stream.
        // ===============================================================

        private JObject ReadJsonObject(string filePath)
        {
            using (FileStream stream = File.OpenRead(filePath))
            using (StreamReader textReader = new StreamReader(stream))
            using (JsonTextReader jsonReader = new JsonTextReader(textReader))
            {
                return JObject.Load(jsonReader);
            }
        }

        // ===============================================================
        // Section: Read Steam Game
        // Purpose: Reads an individual Steam JSON file.
        // ===============================================================

        private IntegratedGameData ReadSteamGame(string filePath)
        {
            JObject gameData = ReadJsonObject(filePath);

            // Get the AppID from the filename.
            string gameID = Path.GetFileNameWithoutExtension(filePath);

            // Locate the application data.
            JToken appData = gameData[gameID];

            if (appData == null)
            {
                return null;
            }

            // Retrieve the detailed game information.
            JToken data = appData["data"];

            if (data == null)
            {
                return null;
            }

            // Create the integrated game record.
            IntegratedGameData game = new IntegratedGameData
            {
                // Save the Steam game name.
                Name = (string)data["name"],

                // Save the platform as PC if it is a Steam game.
                Platforms = "PC",

                // Finds if game is listed as free
                IsFree = (bool?)data["is_free"],

                // Convert the Steam price from cents to dollars.
                SteamPrice = ((decimal?)data["price_overview"]?["final"]) / 100m,

                // Save Steam information that RAWG may replace.
                Description = (string)data["short_description"],
                BackgroundImage = (string)data["header_image"],
               // Screenshot = (string)data["screenshots"]?[0]?["path_full"],
               Screenshot = SteamScreenshots(data),
                GameArt = (string)data["background"]

            };

            Console.WriteLine("Integrating Steam Game: " + game.Name);

            return game;
        }
        
        // Max steam screenshots kept
        private const int MaxScreenshots = 20;

        // Collects every screenshot address from JSON
        private static string SteamScreenshots(JToken data)
        {
            JArray shots = data["screenshots"] as JArray;
            if (shots == null) return null;

            List<string> urls = new List<string>();
            foreach (JToken shot in shots)
            {
                string url = (string)shot["path_full"];
                if (!string.IsNullOrWhiteSpace(url)) urls.Add(url);
                if (urls.Count >= MaxScreenshots) break;
            }

            return urls.Count == 0 ? null : string.Join(";", urls);
        }

        // Combines two lists of img addresses separeated by ';'
        private static string MergeScreenshots(string first, string second)
        {
            List<string> all = new List<string>();

            foreach (string list in new[] {first, second})
            {
                if (string.IsNullOrWhiteSpace(list)) continue;

                foreach (string url in list.Split(';'))
                {
                    string u = url.Trim();
                    if (u.Length > 0 && !all.Contains(u, StringComparer.OrdinalIgnoreCase)) all.Add(u);
                }
            }

            return all.Count == 0 ? null : string.Join(";", all);
        }

        // ===============================================================
        // Section: Read GameStop Game
        // Purpose: Reads an individual GameStop JSON file.
        // ===============================================================

        private IntegratedGameData ReadGameStopGame(string filePath)
        {
            JObject data = ReadJsonObject(filePath);

            // Read the GameStop name and price.
            string GSname = (string)data["GameSName"];
            decimal? GSprice = (decimal?)data["GameSPrice"];

            // Check whether a product name is available.
            if (string.IsNullOrWhiteSpace(GSname))
            {
                return null;
            }

            // Separate the game name and platform.
            int separatorIndex = GSname.LastIndexOf(" - ");

            string name;
            string platform;

            if (separatorIndex >= 0)
            {
                name = GSname.Substring(0, separatorIndex);
                platform = GSname.Substring(separatorIndex + 3);
            }
            else
            {
                name = GSname;
                platform = null;
            }

            // Create the integrated game record.
            IntegratedGameData game = new IntegratedGameData
            {
                Name = name.Trim(),
                Platforms = platform,
                GameStopPrice = GSprice
            };

            Console.WriteLine("Integrating GameStop Game: " + game.Name);

            return game;
        }


        // ===============================================================
        // Section: Read RAWG Game
        // Purpose: Reads an individual RAWG JSON file.
        // ===============================================================

        private IntegratedGameData ReadRawgGame(string filePath)
        {
            // Read and parse the JSON file.
            JObject data = ReadJsonObject(filePath);

            // Read the RAWG platforms.
            List<string> platforms = new List<string>();
            JArray platformData = data["platforms"] as JArray;

            if (platformData != null)
            {
                foreach (JToken item in platformData)
                {
                    string platformName = (string)item["platform"]?["name"];

                    if (!string.IsNullOrWhiteSpace(platformName) &&
                        !platforms.Contains(
                            platformName,
                            StringComparer.OrdinalIgnoreCase))
                    {
                        platforms.Add(platformName);
                    }
                }
            }

            // Create the integrated game record.
            IntegratedGameData game = new IntegratedGameData
            {
                Name = (string)data["name"],
                Platforms = string.Join(", ", platforms),
                Description = (string)data["description_raw"],
                BackgroundImage = (string)data["background_image"],
                Screenshot = (string)data["background_image_additional"]
            };

            Console.WriteLine("Integrating RAWG information: " + game.Name);

            return game;
        }


        // ===============================================================
        // Section: Read Source Game
        // Purpose: Selects the appropriate reader for an individual
        // source JSON file.
        // ===============================================================

        private IntegratedGameData ReadSourceGame(
            string source,
            string filePath)
        {
            // Determine which source reader should be used.
            if (source == SteamSource)
            {
                return ReadSteamGame(filePath);
            }

            if (source == GameStopSource)
            {
                return ReadGameStopGame(filePath);
            }

            if (source == RAWGSource)
            {
                return ReadRawgGame(filePath);
            }

            throw new InvalidDataException("Unknown source type: " + source);
        }


        private IntegratedGameData ReadSourceGame(SourceFileInfo sourceFile)
        {
            return ReadSourceGame(sourceFile.Source, sourceFile.FilePath);
        }


        // ===============================================================
        // Section: Add Source Files
        // Purpose: Adds JSON files from a source directory to the list.
        // ===============================================================

        private void AddSourceFiles(
            List<SourceFileInfo> files,
            string source,
            string directory)
        {
            // Get all JSON files in the source directory.
            string[] filePaths = Directory.GetFiles(directory, "*.json");

            // Loop through each file.
            foreach (string filePath in filePaths)
            {
                // Get the filename.
                string fileName = Path.GetFileName(filePath);

                // Ignore the Steam catalog.
                if (source == SteamSource &&
                    fileName.Equals("steam_catalog.json", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // Ignore the GameStop progress file.
                if (source == GameStopSource &&
                    fileName.Equals("gamestop_progress.json", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // Check whether the file still exists.
                if (!File.Exists(filePath))
                {
                    continue;
                }

                // Retrieve file metadata.
                FileInfo info = new FileInfo(filePath);

                // Add the source file information.
                files.Add(new SourceFileInfo
                {
                    Source = source,
                    FileName = fileName,
                    FilePath = filePath,
                    FileSize = info.Length,
                    LastModifiedUtc = info.LastWriteTimeUtc
                });
            }
        }


        // ===============================================================
        // Section: Get Source Files
        // Purpose: Retrieves the current JSON files from each source.
        // ===============================================================

        private List<SourceFileInfo> GetSourceFiles()
        {
            // Create a list to hold the source files.
            List<SourceFileInfo> files = new List<SourceFileInfo>();

            // Retrieve Steam source files.
            AddSourceFiles(files, SteamSource, steamDataDirectory);

            // Retrieve GameStop source files.
            AddSourceFiles(files, GameStopSource, gameStopDataDirectory);

            // Retrieve RAWG source files.
            AddSourceFiles(files, RAWGSource, RAWGDataDirectory);

            // Sort the source files to make their initial processing consistent.
            return files
                .OrderBy(f => f.Source)
                .ThenBy(f => f.FileName)
                .ToList();
        }


        // ===============================================================
        // Section: Build Catalog Lookup
        // Purpose: Creates a dictionary for locating games by name.
        // ===============================================================

        private Dictionary<string, GameCatalogEntry> BuildCatalogLookup()
        {
            // Create a dictionary using normalized game names.
            Dictionary<string, GameCatalogEntry> lookup =
                new Dictionary<string, GameCatalogEntry>(StringComparer.OrdinalIgnoreCase);

            // Loop through existing catalog entries.
            foreach (GameCatalogEntry entry in catalog.Games)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.NormalizedName))
                {
                    continue;
                }

                if (!lookup.ContainsKey(entry.NormalizedName))
                {
                    lookup.Add(entry.NormalizedName, entry);
                }
            }

            return lookup;
        }


        // ===============================================================
        // Section: Find or Create Catalog Entry
        // Purpose: Finds an existing game or assigns a new permanent ID.
        // ===============================================================

        private GameCatalogEntry FindOrCreateCatalogEntry(
            string gameName,
            string normalizedName,
            Dictionary<string, GameCatalogEntry> catalogLookup)
        {
            // Check whether the game already exists in the catalog.
            if (catalogLookup.TryGetValue(
                normalizedName,
                out GameCatalogEntry existingGame))
            {
                return existingGame;
            }

            // Create a new catalog entry.
            GameCatalogEntry newGame = new GameCatalogEntry
            {
                GameID = catalog.NextGameID,
                Name = gameName,
                NormalizedName = normalizedName
            };

            // Increase the ID for the next new game.
            catalog.NextGameID++;

            // Add the new game to the catalog.
            catalog.Games.Add(newGame);

            // Add the game to the lookup dictionary.
            catalogLookup.Add(normalizedName, newGame);

            return newGame;
        }


        // ===============================================================
        // Section: Add Source Reference
        // Purpose: Associates a source file with its integrated game.
        // ===============================================================

        private void AddSourceReference(
            GameCatalogEntry entry,
            SourceFileInfo sourceFile)
        {
            // Check whether this source file is already associated with the game.
            bool alreadyExists = entry.SourceFiles.Any(
                f => f.Source.Equals(sourceFile.Source, StringComparison.OrdinalIgnoreCase) &&
                     f.FileName.Equals(sourceFile.FileName, StringComparison.OrdinalIgnoreCase)
            );

            // Add the source reference if it does not already exist.
            if (!alreadyExists)
            {
                entry.SourceFiles.Add(new CatalogSourceFile
                {
                    Source = sourceFile.Source,
                    FileName = sourceFile.FileName
                });
            }
        }


        // ===============================================================
        // Section: Remove Source Reference
        // Purpose: Removes a source file from its previous game association.
        // ===============================================================

        private void RemoveSourceReference(
            int gameID,
            string source,
            string fileName)
        {
            // Locate the previous catalog entry.
            GameCatalogEntry entry = catalog.Games.FirstOrDefault(g => g.GameID == gameID);

            if (entry == null)
            {
                return;
            }

            // Remove the matching source reference.
            entry.SourceFiles.RemoveAll(
                f => f.Source.Equals(source, StringComparison.OrdinalIgnoreCase) &&
                     f.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase)
            );
        }


        // ===============================================================
        // Section: Build Progress Lookup
        // Purpose: Creates a dictionary for locating previously processed
        // source files.
        // ===============================================================

        private Dictionary<string, ProcessedSourceFile> BuildProgressLookup()
        {
            // Create a dictionary for the progress entries.
            Dictionary<string, ProcessedSourceFile> lookup =
                new Dictionary<string, ProcessedSourceFile>(StringComparer.OrdinalIgnoreCase);

            // Loop through the previously processed files.
            foreach (ProcessedSourceFile file in progress.ProcessedFiles)
            {
                if (file == null || string.IsNullOrWhiteSpace(file.Source) ||
                    string.IsNullOrWhiteSpace(file.FileName))
                {
                    continue;
                }

                string key = SourceKey(file.Source, file.FileName);

                if (!lookup.ContainsKey(key))
                {
                    lookup.Add(key, file);
                }
            }

            return lookup;
        }


        // ===============================================================
        // Section: Check File Changes
        // Purpose: Determines whether a source file is new or modified.
        // ===============================================================

        private bool HasChanged(
            SourceFileInfo sourceFile,
            ProcessedSourceFile previousFile)
        {
            // A missing progress entry means this is a new source file.
            if (previousFile == null)
            {
                return true;
            }

            // Check whether the file size or modification date changed.
            return sourceFile.FileSize != previousFile.FileSize ||
                   sourceFile.LastModifiedUtc != previousFile.LastModifiedUtc;
        }


        // ===============================================================
        // Section: Update Progress Record
        // Purpose: Records a successfully processed source file.
        // ===============================================================

        private void UpdateProgressRecord(
            SourceFileInfo sourceFile,
            int? gameID)
        {
            // Remove the previous progress entry for this file.
            progress.ProcessedFiles.RemoveAll(
                f => f.Source.Equals(sourceFile.Source, StringComparison.OrdinalIgnoreCase) &&
                     f.FileName.Equals(sourceFile.FileName, StringComparison.OrdinalIgnoreCase)
            );

            // Add the updated progress record.
            progress.ProcessedFiles.Add(new ProcessedSourceFile
            {
                Source = sourceFile.Source,
                FileName = sourceFile.FileName,
                FileSize = sourceFile.FileSize,
                LastModifiedUtc = sourceFile.LastModifiedUtc,
                GameID = gameID
            });
        }


        // ===============================================================
        // Section: Reconcile Missing Source Files
        // Purpose: Removes references to source files that no longer exist.
        // ===============================================================

        private void ReconcileMissingSourceFiles(
            HashSet<string> currentSourceKeys,
            HashSet<int> affectedGameIDs)
        {
            // Loop through each catalog entry.
            foreach (GameCatalogEntry entry in catalog.Games)
            {
                // Identify the source files that no longer exist.
                List<CatalogSourceFile> missingFiles = entry.SourceFiles
                    .Where(f => !currentSourceKeys.Contains(SourceKey(f.Source, f.FileName)))
                    .ToList();

                // Remove the missing source references.
                foreach (CatalogSourceFile file in missingFiles)
                {
                    entry.SourceFiles.Remove(file);

                    // Mark the associated game for updating.
                    affectedGameIDs.Add(entry.GameID);
                }
            }

            // Remove progress entries for source files that no longer exist.
            progress.ProcessedFiles.RemoveAll(
                f => !currentSourceKeys.Contains(SourceKey(f.Source, f.FileName))
            );
        }


        // ===============================================================
        // Section: Read Game Sources
        // Purpose: Reads all source files associated with one catalog entry.
        // ===============================================================

        private void ReadGameSources(
            GameCatalogEntry entry,
            Dictionary<string, IntegratedGameData> changedData,
            List<IntegratedGameData> steamGames,
            List<IntegratedGameData> gameStopGames,
            List<IntegratedGameData> rawgGames)
        {
            // Loop through the source files associated with this game.
            foreach (CatalogSourceFile sourceFile in entry.SourceFiles)
            {
                // Get the source file path.
                string filePath = GetSourceFilePath(sourceFile.Source, sourceFile.FileName);

                // Check whether the source file still exists.
                if (!File.Exists(filePath))
                {
                    continue;
                }

                // Create the source file key.
                string sourceKey = SourceKey(sourceFile.Source, sourceFile.FileName);

                // Check whether the source file was already read during this update.
                if (!changedData.TryGetValue(sourceKey, out IntegratedGameData game))
                {
                    // Read the existing source file.
                    game = ReadSourceGame(sourceFile.Source, filePath);
                }

                // Check whether a game was successfully read.
                if (game == null)
                {
                    continue;
                }

                // Add the game to the appropriate source list.
                if (sourceFile.Source == SteamSource)
                {
                    steamGames.Add(game);
                }
                else if (sourceFile.Source == GameStopSource)
                {
                    gameStopGames.Add(game);
                }
                else if (sourceFile.Source == RAWGSource)
                {
                    rawgGames.Add(game);
                }
            }
        }


        // ===============================================================
        // Section: Merge Platforms
        // Purpose: Combines platform information without adding duplicates.
        // ===============================================================

        private void MergePlatforms(IntegratedGameData existingGame, string newPlatforms)
        {
            // Create a list to hold the existing platforms.
            List<string> platforms = new List<string>();

            // Read the existing platforms.
            if (!string.IsNullOrWhiteSpace(existingGame.Platforms))
            {
                platforms.AddRange(
                    existingGame.Platforms
                        .Split(',')
                        .Select(p => p.Trim())
                        .Where(p => !string.IsNullOrWhiteSpace(p))
                );
            }

            // Check whether new platform information is available.
            if (!string.IsNullOrWhiteSpace(newPlatforms))
            {
                // Loop through the new platforms.
                foreach (string platform in newPlatforms.Split(','))
                {
                    string trimmedPlatform = platform.Trim();

                    // Check whether the platform is already included.
                    if (!string.IsNullOrWhiteSpace(trimmedPlatform) &&
                        !platforms.Contains(trimmedPlatform, StringComparer.OrdinalIgnoreCase))
                    {
                        // Add the platform.
                        platforms.Add(trimmedPlatform);
                    }
                }
            }

            // Combine the platforms into a single string.
            existingGame.Platforms = string.Join(", ", platforms);
        }


        // ===============================================================
        // Section: Transfer Steam Data
        // Purpose: Transfers Steam information into an existing game record.
        // ===============================================================

        private void TransferSteamData(
            IntegratedGameData existingGame,
            IntegratedGameData steamGame)
        {
            // Transfer the Steam pricing information.
            existingGame.SteamPrice = steamGame.SteamPrice;

            // Transfer the Steam platform information.
            MergePlatforms(existingGame, steamGame.Platforms);

            // Transfer the Steam description and images if available.
            if (!string.IsNullOrWhiteSpace(steamGame.Description))
            {
                existingGame.Description = steamGame.Description;
            }

            if (!string.IsNullOrWhiteSpace(steamGame.BackgroundImage))
            {
                existingGame.BackgroundImage = steamGame.BackgroundImage;
            }

            if (!string.IsNullOrWhiteSpace(steamGame.Screenshot))
            {
                //existingGame.Screenshot = steamGame.Screenshot;
                existingGame.Screenshot = MergeScreenshots(steamGame.Screenshot, existingGame.Screenshot);
            }

            if (!string.IsNullOrWhiteSpace(steamGame.GameArt))
            {
                existingGame.GameArt = steamGame.GameArt;
            }

            if (steamGame.IsFree.HasValue) existingGame.IsFree = steamGame.IsFree;
        }


        // ===============================================================
        // Section: Transfer RAWG Data
        // Purpose: Transfers RAWG information into an existing game record.
        // Only transfers fields supplied by RAWG.
        // ===============================================================

        private void TransferRawgData(
            IntegratedGameData existingGame,
            IntegratedGameData rawgGame)
        {
            // Transfer the RAWG platform information.
            MergePlatforms(existingGame, rawgGame.Platforms);

            // Transfer the RAWG description if available.
            if (!string.IsNullOrWhiteSpace(rawgGame.Description))
            {
                existingGame.Description = rawgGame.Description;
            }

            // Transfer the RAWG background image if available.
            if (!string.IsNullOrWhiteSpace(rawgGame.BackgroundImage))
            {
                existingGame.BackgroundImage = rawgGame.BackgroundImage;
            }

            // Transfer the RAWG screenshot if available.
            if (!string.IsNullOrWhiteSpace(rawgGame.Screenshot))
            {
                //existingGame.Screenshot = rawgGame.Screenshot;
                existingGame.Screenshot = MergeScreenshots(existingGame.Screenshot, rawgGame.Screenshot);
            }

            // RAWG does not provide GameArt or store pricing.
            // Those fields are intentionally left unchanged.
        }


        // ===============================================================
        // Section: Consolidate GameStop Games
        // Description: Removes duplicate GameStop entries while retaining
        // their platforms and lowest available GameStop price.
        // ===============================================================

        private List<IntegratedGameData> ConsolidateGS(
            List<IntegratedGameData> integratedGSGames)
        {
            // Create a dictionary to hold the consolidated games.
            Dictionary<string, IntegratedGameData> consolidatedGames =
                new Dictionary<string, IntegratedGameData>(StringComparer.OrdinalIgnoreCase);

            // Loop through the GameStop games.
            foreach (IntegratedGameData game in integratedGSGames)
            {
                // Check whether the game name is empty.
                if (game == null || string.IsNullOrWhiteSpace(game.Name))
                {
                    continue;
                }

                // Normalize the game name.
                string normalizedName = NormalizeGameName(game.Name);

                // Check whether the game already exists in the dictionary.
                if (!consolidatedGames.ContainsKey(normalizedName))
                {
                    // Create a new integrated game record.
                    consolidatedGames[normalizedName] = new IntegratedGameData
                    {
                        Name = game.Name,
                        Platforms = game.Platforms,
                        GameStopPrice = game.GameStopPrice
                    };
                }
                else
                {
                    // Retrieve the existing game.
                    IntegratedGameData existingGame = consolidatedGames[normalizedName];

                    // Combine the platform information.
                    MergePlatforms(existingGame, game.Platforms);

                    // Check whether the current price is lower.
                    if (game.GameStopPrice.HasValue &&
                        (!existingGame.GameStopPrice.HasValue ||
                         game.GameStopPrice.Value < existingGame.GameStopPrice.Value))
                    {
                        // Update the GameStop price.
                        existingGame.GameStopPrice = game.GameStopPrice;
                    }
                }
            }

            return consolidatedGames.Values.ToList();
        }


        // ===============================================================
        // Section: Calculate Game Prices
        // Purpose: Calculates the average, lowest, and current prices.
        // ===============================================================

        private void CalculateGamePrices(IntegratedGameData game)
        {
            // Check whether both stores have pricing information.
            if (game.SteamPrice.HasValue && game.GameStopPrice.HasValue)
            {
                // Calculate the average price between both stores.
                game.AveragePrice =
                    (game.SteamPrice.Value + game.GameStopPrice.Value) / 2m;

                // Determine which store has the lowest price.
                if (game.SteamPrice.Value < game.GameStopPrice.Value)
                {
                    game.LowestPrice = game.SteamPrice;
                    game.BestStore = "Steam";
                }
                else
                {
                    game.LowestPrice = game.GameStopPrice;
                    game.BestStore = "GameStop";
                }
            }
            // Check whether only Steam has pricing information.
            else if (game.SteamPrice.HasValue)
            {
                game.AveragePrice = game.SteamPrice;
                game.LowestPrice = game.SteamPrice;
                game.BestStore = "Steam";
            }
            // Check whether only GameStop has pricing information.
            else if (game.GameStopPrice.HasValue)
            {
                game.AveragePrice = game.GameStopPrice;
                game.LowestPrice = game.GameStopPrice;
                game.BestStore = "GameStop";
            }
            else
            {
                // No pricing information is available.
                game.AveragePrice = null;
                game.LowestPrice = null;
                game.BestStore = null;
            }

            // Set the current price to the lowest available price.
            game.CurrentPrice = game.LowestPrice;
        }


        // ===============================================================
        // Section: Merge Data
        // Purpose: Combines Steam, GameStop, and RAWG information into
        // one integrated game record.
        // ===============================================================

        private List<IntegratedGameData> MergeData(
            List<IntegratedGameData> integratedSteamGames,
            List<IntegratedGameData> integratedGSGames,
            List<IntegratedGameData> integratedRawgGames)
        {
            // Remove duplicate data from GameStop games.
            List<IntegratedGameData> mergedGames = ConsolidateGS(integratedGSGames);

            // Create a dictionary to locate the merged games.
            Dictionary<string, IntegratedGameData> mergedLookup =
                mergedGames.ToDictionary(
                    g => NormalizeGameName(g.Name),
                    g => g,
                    StringComparer.OrdinalIgnoreCase
                );

            // Match Steam games and add their information.
            foreach (IntegratedGameData steamGame in integratedSteamGames)
            {
                // Normalize the Steam game name.
                string normalizedName = NormalizeGameName(steamGame.Name);

                if (string.IsNullOrWhiteSpace(normalizedName))
                {
                    continue;
                }

                // Check whether the Steam game already exists.
                if (mergedLookup.TryGetValue(normalizedName, out IntegratedGameData existingGame))
                {
                    // Transfer Steam information to the existing game.
                    TransferSteamData(existingGame, steamGame);
                }
                else
                {
                    // Add the Steam game to the merged list.
                    mergedGames.Add(steamGame);

                    // Add the Steam game to the lookup dictionary.
                    mergedLookup.Add(normalizedName, steamGame);
                }
            }

            // Match the RAWG games and their information.
            foreach (IntegratedGameData rawgGame in integratedRawgGames)
            {
                // Normalize the RAWG game name.
                string normalizedName = NormalizeGameName(rawgGame.Name);

                if (string.IsNullOrWhiteSpace(normalizedName))
                {
                    continue;
                }

                // Check whether the RAWG game already exists.
                if (mergedLookup.TryGetValue(normalizedName, out IntegratedGameData existingGame))
                {
                    // Transfer RAWG information to the existing game.
                    TransferRawgData(existingGame, rawgGame);
                }
                else
                {
                    // Add the RAWG game to the merged list.
                    mergedGames.Add(rawgGame);

                    // Add the RAWG game to the lookup dictionary.
                    mergedLookup.Add(normalizedName, rawgGame);
                }
            }

            // Calculate pricing for each merged game.
            foreach (IntegratedGameData game in mergedGames)
            {
                CalculateGamePrices(game);
                Console.WriteLine("Integrating files into: " + game.Name);
            }

            // Return the merged list.
            return mergedGames;
        }


        // ===============================================================
        // Section: Write Game Data
        // Purpose: Creates or updates the integrated JSON file using
        // the permanent GameID assigned by the catalog.
        // ===============================================================

        private void WriteGameData(int gameID, IntegratedGameData game)
        {
            // Construct the JSON file path.
            string filePath = GetIntegratedGameFilePath(gameID);

            // Write the integrated game information.
            WriteJsonAtomically(filePath, game);
        }


        // ===============================================================
        // Section: Delete Game Data
        // Purpose: Removes an integrated JSON file when its catalog
        // entry no longer has any source files.
        // ===============================================================

        private void DeleteGameData(int gameID)
        {
            // Construct the JSON file path.
            string filePath = GetIntegratedGameFilePath(gameID);

            // Check whether the file exists.
            if (File.Exists(filePath))
            {
                // Delete the integrated game file.
                File.Delete(filePath);
            }
        }


        // ===============================================================
        // Section: Load Catalog
        // Purpose: Loads the saved integrated game catalog.
        // ===============================================================

        private GameCatalog LoadCatalog()
        {
            // Check to see if the catalog is already loaded into memory.
            if(catalog != null)
            {
                return catalog;
            }

            // Create a new catalog if one does not exist.
            if (!File.Exists(catalogFilePath))
            {
                catalog = new GameCatalog();
                return catalog;
            }

            // Read the saved catalog.
            GameCatalog savedCatalog;

            try
            {
                using(FileStream stream = File.OpenRead(catalogFilePath))
                using(StreamReader textReader = new StreamReader(stream))
                using(JsonTextReader jsonReader = new JsonTextReader(textReader))
                {
                    savedCatalog = JsonSerializer.CreateDefault().Deserialize<GameCatalog>(jsonReader);
                }
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(
                    "The integrated game catalog could not be read.",
                    ex
                );
            }

            // Check whether the catalog was successfully loaded.
            if (savedCatalog == null)
            {
                throw new InvalidDataException(
                    "The integrated game catalog is empty or invalid."
                );
            }

            // Initialize missing collections.
            if (savedCatalog.Games == null)
            {
                savedCatalog.Games = new List<GameCatalogEntry>();
            }

            // Ensure every entry has its required information.
            foreach (GameCatalogEntry entry in savedCatalog.Games)
            {
                if (entry.SourceFiles == null)
                {
                    entry.SourceFiles = new List<CatalogSourceFile>();
                }

                if (string.IsNullOrWhiteSpace(entry.NormalizedName))
                {
                    entry.NormalizedName = NormalizeGameName(entry.Name);
                }
            }

            // Determine the highest existing GameID.
            int highestID = savedCatalog.Games.Count == 0
                ? 0
                : savedCatalog.Games.Max(g => g.GameID);

            // Make sure the next ID is not already in use.
            if (savedCatalog.NextGameID <= highestID)
            {
                savedCatalog.NextGameID = highestID + 1;
            }

            // Store the catalog in memory.
            catalog = savedCatalog;

            return savedCatalog;
        }


        // ===============================================================
        // Section: Save Catalog
        // Purpose: Saves the integrated game catalog.
        // ===============================================================

        private void SaveCatalog()
        {
            WriteJsonAtomically(catalogFilePath, catalog);
        }


        // ===============================================================
        // Section: Load Progress
        // Purpose: Loads the previously saved integration progress.
        // ===============================================================

        private IntegrationProgress LoadProgress()
        {
            // Check whether progress is already loaded into memory.
            if (progress != null)
            {
                return progress;
            }

            // Create a new progress record if one does not exist.
            if (!File.Exists(progressFilePath))
            {
                progress = new IntegrationProgress();
                return progress;
            }

            // Read the saved progress directly from the file.
            IntegrationProgress savedProgress;

            try
            {
                using (FileStream stream = File.OpenRead(progressFilePath))
                using (StreamReader textReader = new StreamReader(stream))
                using (JsonTextReader jsonReader = new JsonTextReader(textReader))
                {
                    savedProgress = JsonSerializer.CreateDefault()
                        .Deserialize<IntegrationProgress>(jsonReader);
                }
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(
                    "The integration progress file could not be read.",
                    ex
                );
            }

            // Check whether progress was successfully loaded.
            if (savedProgress == null)
            {
                throw new InvalidDataException(
                    "The integration progress file is empty or invalid."
                );
            }

            // Initialize the progress collection if necessary.
            if (savedProgress.ProcessedFiles == null)
            {
                savedProgress.ProcessedFiles = new List<ProcessedSourceFile>();
            }

            // Store progress in memory.
            progress = savedProgress;

            return progress;
        }


        // ===============================================================
        // Section: Save Progress
        // Purpose: Saves the files that have already been processed.
        // ===============================================================

        private void SaveProgress()
        {
            WriteJsonAtomically(progressFilePath, progress);
        }


        // ===============================================================
        // Section: Search Catalog
        // Purpose: Searches the integrated game catalog and returns
        // the IDs of games that match the requested name.
        // ===============================================================

        public async Task<List<int>> SearchCatalog(string searchTerm, int MaxResults)
        {
            // Checking if search input is empty.
            if(string.IsNullOrWhiteSpace(searchTerm) || MaxResults <= 0)
            {
                return new List<int>();
            }
            // Wait until the catalog is available in memory for search.
            await integrationGate.WaitAsync();

            try
            {
                // Retrieve the catalog already loaded into memory.
                GameCatalog savedCatalog = LoadCatalog();

                // Normalize the search term.
                string normalizedSearch = NormalizeGameName(searchTerm);

                // Locate the games that match the requested name.
                return savedCatalog.Games.Where(g => !string.IsNullOrWhiteSpace(g.NormalizedName) && g.NormalizedName.IndexOf(normalizedSearch, StringComparison.OrdinalIgnoreCase) >= 0).Select(g => g.GameID).Take(MaxResults).ToList();
            }
            finally
            {
                // Release the catalog lock.
                integrationGate.Release();
            }
        }


        // ===============================================================
        // Section: Update Game Data
        // Purpose: Identifies new or modified source files and updates
        // the corresponding integrated game records.
        // ===============================================================

        public async Task<List<int>> UpdateGameDataAsync()
        {
            // Wait until the integration process is available.
            await integrationGate.WaitAsync();

            try
            {
                // List of modified stuff for searches.
                List<int> updatedGameIDs = new List<int>();
                // Check whether the catalog already exists.
                bool catalogAlreadyExists = File.Exists(catalogFilePath);

                // Load the existing game catalog.
                catalog = LoadCatalog();

                // Load the existing integration progress.
                progress = LoadProgress();

                // If the catalog is missing, rebuild the source associations.
                if (!catalogAlreadyExists)
                {
                    progress = new IntegrationProgress();
                }

                // Retrieve the current source files.
                List<SourceFileInfo> sourceFiles = GetSourceFiles();

                // Create a list of source files that currently exist.
                HashSet<string> currentSourceKeys = new HashSet<string>(
                    sourceFiles.Select(f => SourceKey(f.Source, f.FileName)),
                    StringComparer.OrdinalIgnoreCase
                );

                // Track which integrated games need to be updated.
                HashSet<int> affectedGameIDs = new HashSet<int>();

                // Remove references to source files that no longer exist.
                ReconcileMissingSourceFiles(currentSourceKeys, affectedGameIDs);

                // Rebuild integrated records that are unexpectedly missing.
                foreach (GameCatalogEntry entry in catalog.Games)
                {
                    if (!File.Exists(GetIntegratedGameFilePath(entry.GameID)))
                    {
                        affectedGameIDs.Add(entry.GameID);
                    }
                }

                // Create a lookup for the existing catalog entries.
                Dictionary<string, GameCatalogEntry> catalogLookup = BuildCatalogLookup();

                // Create a lookup for previously processed source files.
                Dictionary<string, ProcessedSourceFile> progressLookup = BuildProgressLookup();

                // Hold the source data that has been read during this update.
                Dictionary<string, IntegratedGameData> changedData =
                    new Dictionary<string, IntegratedGameData>(StringComparer.OrdinalIgnoreCase);

                // Hold the source files whose processing needs to be recorded.
                List<PendingSourceFile> pendingFiles = new List<PendingSourceFile>();

                // -------------------------------------------------------
                // Identify new and modified source files.
                // -------------------------------------------------------

                foreach (SourceFileInfo sourceFile in sourceFiles)
                {
                    // Identify the current source file.
                    string sourceKey = SourceKey(sourceFile.Source, sourceFile.FileName);

                    // Check whether this source file was previously processed.
                    progressLookup.TryGetValue(sourceKey, out ProcessedSourceFile previousFile);

                    // Skip files that have not changed.
                    if (!HasChanged(sourceFile, previousFile))
                    {
                        continue;
                    }

                    // Read the source file.
                    IntegratedGameData game;

                    try
                    {
                        game = ReadSourceGame(sourceFile);
                    }
                    catch (Exception ex)
                    {
                        // Display an error if the source file cannot be read.
                        Console.WriteLine(
                            "Unable to read " + sourceFile.FileName + ": " + ex.Message
                        );

                        // Leave the file unprocessed so it can be attempted again.
                        continue;
                    }

                    // Check whether the source file contains a valid game name.
                    if (game == null || string.IsNullOrWhiteSpace(game.Name))
                    {
                        // Remove any previous association if the file no longer
                        // contains a valid game name.
                        if (previousFile != null && previousFile.GameID.HasValue)
                        {
                            RemoveSourceReference(
                                previousFile.GameID.Value,
                                sourceFile.Source,
                                sourceFile.FileName
                            );

                            affectedGameIDs.Add(previousFile.GameID.Value);
                        }

                        // Record the file so it does not need to be checked again
                        // until it changes.
                        pendingFiles.Add(new PendingSourceFile
                        {
                            SourceFile = sourceFile,
                            GameID = null
                        });

                        continue;
                    }

                    // Normalize the game name before searching the catalog.
                    string normalizedName = NormalizeGameName(game.Name);

                    // Find the game or generate a new catalog entry.
                    GameCatalogEntry entry = FindOrCreateCatalogEntry(
                        game.Name,
                        normalizedName,
                        catalogLookup
                    );

                    // Check whether this file was previously associated with
                    // a different game.
                    if (previousFile != null &&
                        previousFile.GameID.HasValue &&
                        previousFile.GameID.Value != entry.GameID)
                    {
                        // Remove the old source association.
                        RemoveSourceReference(
                            previousFile.GameID.Value,
                            sourceFile.Source,
                            sourceFile.FileName
                        );

                        // The previous game needs to be rebuilt.
                        affectedGameIDs.Add(previousFile.GameID.Value);
                    }

                    // Associate the source file with the catalog entry.
                    AddSourceReference(entry, sourceFile);

                    // Save the newly read source data temporarily.
                    changedData[sourceKey] = game;

                    // Record the file for progress tracking.
                    pendingFiles.Add(new PendingSourceFile
                    {
                        SourceFile = sourceFile,
                        GameID = entry.GameID
                    });

                    // The associated game needs to be rebuilt.
                    affectedGameIDs.Add(entry.GameID);
                }

                // -------------------------------------------------------
                // Remove catalog entries that no longer have source files.
                // -------------------------------------------------------

                List<GameCatalogEntry> emptyEntries = catalog.Games
                    .Where(g => g.SourceFiles.Count == 0)
                    .ToList();

                foreach (GameCatalogEntry entry in emptyEntries)
                {
                    // Mark the game for removal.
                    affectedGameIDs.Add(entry.GameID);

                    // Remove the catalog entry.
                    catalog.Games.Remove(entry);
                }

                // Save the catalog before writing game records.
                // This preserves newly generated IDs if the application closes.
                SaveCatalog();

                // -------------------------------------------------------
                // Rebuild only the affected integrated game records.
                // -------------------------------------------------------

                foreach (int gameID in affectedGameIDs.OrderBy(id => id))
                {
                    // Locate the corresponding catalog entry.
                    GameCatalogEntry entry = catalog.Games.FirstOrDefault(
                        g => g.GameID == gameID
                    );

                    // Check whether the catalog entry still exists.
                    if (entry == null)
                    {
                        // Remove the integrated JSON if the game no longer
                        // has any associated source files.
                        DeleteGameData(gameID);
                        continue;
                    }

                    // Create lists to hold information from each source.
                    List<IntegratedGameData> steamGames = new List<IntegratedGameData>();
                    List<IntegratedGameData> gameStopGames = new List<IntegratedGameData>();
                    List<IntegratedGameData> rawgGames = new List<IntegratedGameData>();

                    // Read all source files associated with this game.
                    ReadGameSources(
                        entry,
                        changedData,
                        steamGames,
                        gameStopGames,
                        rawgGames
                    );

                    // Check whether any source information was available.
                    if (steamGames.Count == 0 &&
                        gameStopGames.Count == 0 &&
                        rawgGames.Count == 0)
                    {
                        DeleteGameData(gameID);
                        continue;
                    }

                    // Merge the source information into one game record.
                    List<IntegratedGameData> mergedGames = MergeData(
                        steamGames,
                        gameStopGames,
                        rawgGames
                    );

                    // Check whether a merged game was returned.
                    if (mergedGames.Count > 0)
                    {
                        // Save the integrated game using its permanent ID.
                        WriteGameData(gameID, mergedGames[0]);

                        updatedGameIDs.Add(gameID);
                    }
                }

                // Update the catalog and save the completed progress.
                SaveCatalog();

                // Record the files that were successfully processed.
                foreach (PendingSourceFile pendingFile in pendingFiles)
                {
                    UpdateProgressRecord(
                        pendingFile.SourceFile,
                        pendingFile.GameID
                    );
                }

                // Save the updated integration progress.
                SaveProgress();
                return updatedGameIDs;
            }
            finally
            {
                // Release the integration lock.
                integrationGate.Release();
            }
        }


        // ===============================================================
        // Section: Supporting Classes
        // Purpose: Defines the catalog, progress, and temporary file data.
        // ===============================================================

        private class GameCatalog
        {
            public int NextGameID { get; set; } = 1;

            public List<GameCatalogEntry> Games { get; set; } =
                new List<GameCatalogEntry>();
        }


        private class GameCatalogEntry
        {
            public int GameID { get; set; }

            public string Name { get; set; }

            public string NormalizedName { get; set; }

            public List<CatalogSourceFile> SourceFiles { get; set; } =
                new List<CatalogSourceFile>();
        }


        private class CatalogSourceFile
        {
            public string Source { get; set; }

            public string FileName { get; set; }
        }


        private class IntegrationProgress
        {
            public List<ProcessedSourceFile> ProcessedFiles { get; set; } =
                new List<ProcessedSourceFile>();
        }


        private class ProcessedSourceFile
        {
            public string Source { get; set; }

            public string FileName { get; set; }

            public long FileSize { get; set; }

            public DateTime LastModifiedUtc { get; set; }

            public int? GameID { get; set; }
        }


        private class SourceFileInfo
        {
            public string Source { get; set; }

            public string FileName { get; set; }

            public string FilePath { get; set; }

            public long FileSize { get; set; }

            public DateTime LastModifiedUtc { get; set; }
        }


        private class PendingSourceFile
        {
            public SourceFileInfo SourceFile { get; set; }

            public int? GameID { get; set; }
        }

    }
}