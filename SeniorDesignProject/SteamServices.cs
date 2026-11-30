using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SeniorDesignProject;

public class SteamService
{
	private readonly HttpClient client;
	private readonly string apiKey;
	private gamesDictionary steamDictionary;

	//Full Steam application catalogue
	private List<SteamApp> steamApps = new List<SteamApp>();

	// File locations.
	private readonly string steamDataDirectory;
	private readonly string catalogFilePath;
	private readonly string progressFilePath;

	// Catalogue loading.
	private bool catalogLoaded = false;
	private readonly SemaphoreSlim catalogLock = new SemaphoreSlim(1, 1);

	// Background updater.
	private int nextAppIndex = 0;
	private const int BatchSize = 50;
	// This gives time before the download of detailed JSON file.
	private const int RequestDelaySeconds = 2;

	// This delay waits after downloading a batch of 50 applications 
	// starting on the next batch.
	private readonly TimeSpan BatchInterval = TimeSpan.FromMinutes(20);

	private CancellationTokenSource updaterCancellation;
	private Task updaterTask;
	public SteamService(string steamAPIkey)
	{
		apiKey = steamAPIkey;
		client = new HttpClient();

		steamDictionary = new gamesDictionary("steam.txt");

		steamDataDirectory = Path.Combine(
			Directory.GetParent(
				AppDomain.CurrentDomain.BaseDirectory
				).Parent.FullName,
			"SteamData"
			);

		Directory.CreateDirectory(steamDataDirectory);

		// Saves the full Steam application catalogue.
		// Saves the trouble of getting the entire catalogue
		// again.

		catalogFilePath = Path.Combine(
			steamDataDirectory,
			"steam_catalog.json"
			);

		// Stores the position of the background updater.

		progressFilePath = Path.Combine(
			steamDataDirectory,
			"steam_progress.txt"
			);

		LoadSavedCatalog();
		LoadProgress();
	}

	// Retrieves the entire Steam application catalogue.
	public async Task<List<SteamApp>> GetAppListAsync()
	{
		await catalogLock.WaitAsync();

		try
		{
			List<SteamApp> allApps = new List<SteamApp>();

			uint? lastAppId = null;
			bool hasMoreResults = true;

			while (hasMoreResults)
			{
				// Creating the parameters for Steam.
				string inputJson = "{\"max_results\": 50000";

				if (lastAppId.HasValue)
				{
					inputJson += ",\"last_appid\":" + lastAppId.Value;
				}

				inputJson += "}";

				// Build the request URL.
				string url =
					"https://api.steampowered.com/IStoreService/GetAppList/v1/" +
					"?key=" + Uri.EscapeDataString(apiKey) +
					"&input_json=" + Uri.EscapeDataString(inputJson);

				// Send the request.
				HttpResponseMessage response = await client.GetAsync(url);

				response.EnsureSuccessStatusCode();

				// Read the JSON response.
				string json = await response.Content.ReadAsStringAsync();

				JObject data = JObject.Parse(json);

				JArray apps = (JArray)data["response"]["apps"];

				// Read each app from the response.
				foreach (JToken app in apps)
				{
					SteamApp steamApp = new SteamApp();

					steamApp.AppId = app["appid"].Value<uint>();
					steamApp.Name = app["name"] == null
						? null
						: app["name"].Value<string>();

					allApps.Add(steamApp);
				}

				// Determine whether Steam has more results.
				JToken moreResults = data["response"]["have_more_results"];

				hasMoreResults = moreResults != null &&
					moreResults.Value<bool>();

				// Save the last App ID for the next request.
				if (apps.Count > 0)
				{
					lastAppId = apps[apps.Count - 1]["appid"].Value<uint>();
				}
				else
				{
					hasMoreResults = false;
				}
			}
			// Update the in-memory catalogue.
			steamApps = allApps;
			catalogLoaded = true;

			// Save the catalogue to disk.
			string jsonCatalog = JsonConvert.SerializeObject(steamApps);

			File.WriteAllText(catalogFilePath, jsonCatalog);

			return allApps;
		}
		finally
		{
			catalogLock.Release();
		}
	}

	// Loads the previously saved catalog.
	private void LoadSavedCatalog()
	{
		if(File.Exists(catalogFilePath))
		{
			string json = File.ReadAllText(catalogFilePath);

			steamApps =
				JsonConvert.DeserializeObject<List<SteamApp>>(json);
			if(steamApps == null)
			{
				steamApps = new List<SteamApp>();
			}

			catalogLoaded = true;
		}
	}

	// Retrieves the catalogue if it has not been loaded yet.
	private async Task EnsureCatalogLoadedAsync()
	{
		if(!catalogLoaded)
		{
			await GetAppListAsync();
		}
	}

	// Searches the full steam application catalogue by name.
	public async Task<List<SteamApp>> GetSteamGame(string gameName)
	{
		if(string.IsNullOrWhiteSpace(gameName))
		{
			return new List<SteamApp>();
		}

		await EnsureCatalogLoadedAsync();

		List<SteamApp> matchingApps = steamApps
			.Where(app => !string.IsNullOrWhiteSpace(app.Name) && app.Name.IndexOf(gameName, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

		return matchingApps;
	}

	// Downloads and save an application's detailed JSON.
	public async Task SaveAppDetailsAsync(uint appID, string appName)
	{
		string url =
			"https://store.steampowered.com/api/appdetails" +
			"?appids=" + appID +
			"&cc=us&l=en";

		HttpResponseMessage response = await client.GetAsync(url);

		response.EnsureSuccessStatusCode();

		string json = await response.Content.ReadAsStringAsync();

		Directory.CreateDirectory(steamDataDirectory);

        // Create a name suitable for the dictionary.
        string appTempName = string.Concat(
            (appName ?? "").Where(
                c => !Path.GetInvalidFileNameChars().Contains(c)
            )
        );

        appTempName = string.Join("", appTempName.Split(' ', '-'));
        appTempName = appTempName.ToLowerInvariant();

        steamDictionary.addGame(appTempName, appID.ToString());

        // Save the detailed JSON using the App ID as the filename.
        string filePath = Path.Combine(
            steamDataDirectory,
            appID + ".json"
        );

        File.WriteAllText(filePath, json);
    }

	// Checks wheter detailed JSON exists before downloading it 
	public async Task EnsureAppDetailsAsync(SteamApp app)
	{
		if(app == null)
		{
			return;
		}

		string filePath = Path.Combine(
			steamDataDirectory,
			app.AppId + ".json"
			);

		if(!File.Exists(filePath))
		{
			await SaveAppDetailsAsync(app.AppId, app.Name);
		}
	}

    // Starts the background detail downloader.
    public async Task StartBackgroundCatalogueUpdaterAsync()
    {
        await EnsureCatalogLoadedAsync();

        if (updaterTask != null && !updaterTask.IsCompleted)
        {
            return;
        }

        updaterCancellation = new CancellationTokenSource();

        updaterTask = UpdateCatalogDetailsAsync(
            updaterCancellation.Token
        );
    }

    // Stops the background detail downloader.
    public async Task StopBackgroundCatalogueUpdaterAsync()
    {
        if (updaterCancellation == null)
        {
            return;
        }

        CancellationTokenSource cancellation = updaterCancellation;
        Task task = updaterTask;

        cancellation.Cancel();

        try
        {
            if (task != null)
            {
                await task;
            }
        }
        catch (OperationCanceledException)
        {
            // The updater was stopped.
        }
        finally
        {
            cancellation.Dispose();
            updaterCancellation = null;
            updaterTask = null;
        }
    }

    // Downloads detailed JSON files in batches of 50.
    // Downloads detailed JSON files in batches of 50.
    private async Task UpdateCatalogDetailsAsync(CancellationToken token)
    {
        while (nextAppIndex < steamApps.Count)
        {
            try
            {
                int appsProcessed = 0;

                while (nextAppIndex < steamApps.Count &&
                       appsProcessed < BatchSize)
                {
                    token.ThrowIfCancellationRequested();

                    SteamApp app = steamApps[nextAppIndex];

                    string filePath = Path.Combine(
                        steamDataDirectory,
                        app.AppId + ".json"
                    );

                    // Only download details if they are missing.
                    if (!File.Exists(filePath) &&
                        !string.IsNullOrWhiteSpace(app.Name))
                    {
                        Console.WriteLine("Downloading: " + app.Name);

                        await SaveAppDetailsAsync(app.AppId,app.Name);
                    }
                    else
                    {
                        Console.WriteLine("Skipping: " + app.Name);
                    }

                    // Move to the next application.
                    nextAppIndex++;

                    SaveProgress();

                    appsProcessed++;

                    // Delay between individual requests.
                    if (appsProcessed < BatchSize &&
                        nextAppIndex < steamApps.Count)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(RequestDelaySeconds),token);
                    }
                }

                Console.WriteLine("Batch completed. Applications processed: " + appsProcessed);

                // Wait 20 minutes before starting another batch.
                if (nextAppIndex < steamApps.Count)
                {
                    Console.WriteLine("Next batch will begin in 20 minutes.");

                    await Task.Delay(BatchInterval, token);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Steam updater error: " + ex.Message);

                // Retry after 20 minutes.
                await Task.Delay(BatchInterval, token);
            }
        }

        Console.WriteLine("Steam catalogue downloading completed.");
    }

    // Saves the updater's current position
    private void SaveProgress()
	{
		File.WriteAllText(progressFilePath, nextAppIndex.ToString());
	}

	// Loads the updater's previous position.
	private void LoadProgress()
	{
		if(File.Exists(progressFilePath))
		{
			int savedIndex;

			if(int.TryParse(File.ReadAllText(progressFilePath), out savedIndex))
			{
				nextAppIndex = Math.Max(0, savedIndex);
			}
		}
	}
}
