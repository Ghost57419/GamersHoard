using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Playwright;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ZstdSharp.Unsafe;
using System.Drawing.Text;
using System.CodeDom;
using System.Net.Http;
using System.Threading;

namespace SeniorDesignProject
{
    public class DataRetrieval
    {
        // ===============================================================
        // Class Variables Section
        // Purpose: Stores important variables used throughout the class.
        // ===============================================================

        private readonly DataIntegration dataIntegration;

        /*
         * Class variables required for Playwright operations.
         */

        // The GameStopData directory used to hold the JSON files for GameStop
        private readonly string gameStopDataDirectory;

        // The GameStop catalog File Path.
        private readonly string gProgressFilePath;

        // Holds the page information across the class.
        IPage page;

        // Declare a playwright to be used, so that playwright can be used
        // by other methods. 
        private IPlaywright playwright;

        // Declare the browser to be used, so that the browser can be used
        // by other methods.
        private IBrowser browser;

        /*
         * Class variables required for steam operations.
         */

        // Used to communicate with the Steam API.
        private readonly HttpClient client;

        // Steam API key
        private readonly string ApiKey;

        // Create a more permanent steam application catalogue to pull from
        // so that the rest of the class can use it. It is a list of SteamApp
        // objects.
        private List<SteamApp> steamApps = new List<SteamApp>();

        // Place a lock on the catalog data so that more than one operation can't
        // access it at the same time.
        private readonly SemaphoreSlim catalogLock = new SemaphoreSlim(1, 1);

        // This lock is specifically for search results.
        private readonly SemaphoreSlim retrievalGate = new SemaphoreSlim(1, 1);

        // File locations from steam.
        private readonly string steamDataDirectory; // Contains the directory where the steam data is stored.
        private readonly string catalogFilePath; // Contains the file path for the saved Steam application catalog.

        // Track wheter the Steam application has been loaded.
        private bool catalogLoaded = false;

        // Progress file location.
        private readonly string progressFilePath;

        // Background updater variables.

        // Next App in the Index
        private int nextAppIndex = 0;

        // The amount of JSON files that are saved in the current batch.
        private const int BatchSize = 50;

        // Requesting a 1 second delay between json downloads.
        private const int RequestDelaySeconds = 1;

        // Gives a timespan of 10 minutes between batches of JSON downloads.
        private readonly TimeSpan BatchInterval = TimeSpan.FromMinutes(1);

        // Stores the cancellation source used to stop the background updater.
        private CancellationTokenSource updaterCancellation;

        // Stores the background task responsible for updating the Steam catalogue details.
        private Task updaterTask;


// ===============================================================
// Playwright Operations Section
// Purpose: 
// ===============================================================

        // ===============================================================
        // Chromium Section
        // Purpose: The Chromium Section is used to make sure that the 
        // User has Chromium installed onto their system for the purposes
        // of having a Chrome browser to obtain GameStop information.
        // ===============================================================
        private async Task InstallChromium()
        {
            IPlaywright playwright = null;
            IBrowser browser = null;

            // A try block which detects if Chromium is already installed on
            // the users computer for playwright to use.
            try
            {
                // Awaiting a response from playwright.
                playwright = await Playwright.CreateAsync();

                // Awaiting a response from the browser that playwright it going to use. 
                browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
            }
            // A catch block that sees if there is no response from Chromium.
            catch (PlaywrightException)
            {
                // A console line which lets the developer know that Chromium is being installed.
                Console.WriteLine("Installing Chromium...");

                // Running task to install playwright for the user.
                await Task.Run(() => { Microsoft.Playwright.Program.Main(new string[] { "install", "chromium" }); });

                // A console line which lets the developer know that Chromium has finished its installation.
                Console.WriteLine("Chromium installation completed.");
            }
            // This finally block error checks once again if the browser and playwright are active.
            // if true, then the browser and playwright are disposed of so they are free to be used later.
            finally
            {
                if (browser != null)
                {
                    // Closing the browser.
                    await browser.CloseAsync();
                }
                if (playwright != null)
                {
                    playwright.Dispose();
                }
            }
        }

        // ===============================================================
        // Lauch Playwright Section
        // Purpose: Launch Playwright so that it can be used to scrape
        // data by acting as a user.
        // ===============================================================
        private async Task<IPlaywright> LaunchPlaywright()
        {
            // Create an instance of Playwright.
            IPlaywright playwright = await Playwright.CreateAsync();
            return playwright;
        }

        // ===============================================================
        // Chromium Launch Section
        // Purpose: Lauch the Chromium browser so that it can be used 
        // by playwright.
        // ===============================================================
        private async Task<IBrowser> LaunchChromium(IPlaywright playwright, int attempt = 1)
        {
            // Create a loop that error checks if the Browser is unable to launch
            // Checking to see if Chromium is installed.
            await InstallChromium();

            // Create an instance of the browser.
            IBrowser browser = null;

            // Attempt to Launch Chromium
            try
            {
                browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true }); // Change to True to hide the browser, and change to false to show.
            }
            // Catching if Chromium isn't installed and lauch cannot commence.
            catch(PlaywrightException)
            {
                // Check to see if another attempt has been made.
                if(attempt >= 2)
                {
                    // Inform the developer of the issue.
                    Console.WriteLine("Unable to lauch Chromium");
                    throw;
                }

                // Attempt to install Chromium again.
                await InstallChromium();

                // Recursive call
                return await LaunchChromium(playwright, attempt + 1);
            }

            return browser;
        }

        // ===============================================================
        // Navigation Section
        // Purpose: This section navigates to the requested page and makes
        // sure that the page is valid by waiting for the product cards to
        // appear.
        // ===============================================================
        private async Task<IPage> Navigation(string url, IBrowser browser)
        {
            // Create a new browser page.
            page = await browser.NewPageAsync();

            // Navigate to requested page and wait for the page to load.
            await page.GotoAsync(url, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30000 });

            // A try block that waits to see if any product containers appears.
            try
            {
                // Try to locate the product cards on the page.
                await page.WaitForSelectorAsync(".product-grid-tile-wrapper", new PageWaitForSelectorOptions{ Timeout = 10000 });

                // returning the page since it is valid
                return page;
            }
            // The catch activates if the product cards cannot be located.
            catch(PlaywrightException)
            {
                string pageTitle = await page.TitleAsync();
                string pageText = await page.Locator("body").InnerTextAsync();

                Console.WriteLine("Products containers were not found.");
                Console.WriteLine("Page title: " + pageTitle);
                Console.WriteLine("Page content: " + pageText);

                return page;
            }
        }

        // ===============================================================
        // Retrieve Products Section.
        // Purpose: This section retrieves the actual product information
        // from each product card. It then adds them to the products list
        // of GameStopData Objects.
        // ===============================================================
        private async Task<List<GameStopData>> GetProductInfo(IPage page)
        {
            // Create a temporary list of GameStopData objects.
            List<GameStopData> products = new List<GameStopData>();

            // This loop activates while the page can find a next page
            // and while the product cards on the page can be located.
            // Locating all of the product containers
            ILocator productElements = page.Locator(".product-tile");

            // getting a count for the number of products.
            int productCount = await productElements.CountAsync();

            // Using an inner for loop to extract the information based on the count.
            for (int i = 0; i < productCount; i++)
            {
                // Locating the element at index i of the page.
                ILocator product = productElements.Nth(i);

                // Retrieve the name value of the product.
                string title = await product.GetAttributeAsync("data-cnstrc-item-name");

                // Retrieve the price value of the product.
                string price = await product.GetAttributeAsync("data-cnstrc-item-price");

                // Create a GameStopData object to store the information.
                GameStopData game = new GameStopData();

                // Storing the title inside of the Name value of the object.
                game.GameSName = title;

                // Check to see if value can be converted from string to decimal for price.
                if (decimal.TryParse(price, out decimal parsedPrice))
                {
                    // If the conversion is successful, then assign it to the price value object
                    // of the object. 
                    game.GameSPrice = parsedPrice;
                }

                // Displaying the retrieved information for testing purposes
                Console.WriteLine("Title: " + game.GameSName);
                Console.WriteLine("Price: $" + game.GameSPrice);
                Console.WriteLine("----------------------");

                // Add product to the list.
                products.Add(game);
            }
            return products;
        }

        // ===============================================================
        // Scraper Section
        // Purpose: This next section does the actual scraping of Data by
        // using the url provided by the constructor. It then places those
        // elements into a list of GameStopData objects.
        // ===============================================================
        private async Task<List<GameStopData>> ScrapeProductsAsync(string url)
        {
            // Creating a temporary list to hold GameStopData objects.
            List<GameStopData> products = new List<GameStopData>();

            // Creating the instance of Playwright.
            playwright =  await LaunchPlaywright();

            // Creating the instance of the browser
            browser = await LaunchChromium(playwright, 1);

            // Navigating to the page to make sure it is valid.
            page = await Navigation(url, browser);

            // Retrieve the products.
            products = await GetProductInfo(page);

            // Returning the list of products.
            return products;
        }

        // ===============================================================
        // Save Next Url Section
        // Purpose: This section is to save the current url that 
        // Playwright is using so that it can it can use it for the next
        // Scrape.
        // ===============================================================
        private async Task<string> GetNextUrl(IPage page)
        {
            // nextUrl 
            string nextUrl = null;
            
            // Locate the next button.
            ILocator nextButton = page.Locator("[data-test-id='link-right-arrow']");

            // If the next button cannot be located set string to null
            if(await nextButton.CountAsync() == 0)
            {
                nextUrl = null;
            }
            else
            {
                nextUrl = await nextButton.GetAttributeAsync("href");
            }
            return nextUrl;
        }

        // ===============================================================
        // Check Empty Section
        // Some of the data retrieved might be empty which would clutter
        // what was saved as trash data. This section checks to see if 
        // Any of the data is useless. If so throw it out. It is a list of
        // the GameStopData type and returns a GameStopData list of valid
        // products.
        // ===============================================================
        private List<GameStopData> ThrowTrash(List<GameStopData> products)
        {
            // Defining the current list being passed in as a new products list.
            List<GameStopData> validProducts = new List<GameStopData>();

            // Looping through the products to see if they contain empty information
            foreach(GameStopData product in products)
            {
                // Check to see if the product name or price is null. If not add to list.
                if (product.GameSName != null && product.GameSPrice != 0)
                {
                    if(product.GameSName != "")
                    {
                        validProducts.Add(product);
                    }
                }
                else
                {
                    continue;
                }
            }
            return validProducts;
        }

        // ===============================================================
        // Save the next URL
        // Purpose: to save the next url that will be used for the next
        // scrape.
        // ===============================================================
        private void saveNextURL(string nextUrl)
        {
            // Convert the next URL into a JSON format.
            string json = JsonConvert.SerializeObject(
                nextUrl,
                Formatting.Indented
                );

            // Save the URL to the progress file, it will overwrite.
            File.WriteAllText(gProgressFilePath, json);
        }

        // ===============================================================
        // JSON Section
        // Purpose: Turns the Data inside of the Data structure into JSON
        // files. 
        // ===============================================================
        private void GameStopJSONFactory(List<GameStopData> products)
        {
            // Starting a loop to go through each of the products.
            foreach(GameStopData product in products)
            {
                // Create a filename using the product name.
                string fileName = string.Join("-", product.GameSName.Split(Path.GetInvalidFileNameChars())) + ".json";

                // Create a complete filepath.
                string filePath = Path.Combine(
                    gameStopDataDirectory,
                    fileName
                    );

                // Convert the product information into JSON.
                string json = JsonConvert.SerializeObject(
                    product,
                    Formatting.Indented
                    );

                // Save the JSON file, overwriting if it already exists.
                File.WriteAllText(filePath, json);
            }
        }

        // ===============================================================
        // Disposal section
        // Purpose: Disposes of unneeded resources such as the page, the
        // playwright, and the browser.
        // ===============================================================

        private async Task Disposal(IBrowser browser)
        {
            // Close the Browser instance
            if(browser != null)
            {
                await browser.CloseAsync();
            }

            // Dispose of the Playwright instance.
            if(playwright != null)
            {
                playwright.Dispose();
                playwright = null;
            }

            // Clear the page reference.
            page = null;
        }

        // ===============================================================
        // Product Organiztion Section
        // Purpose: This function is used to coordinate the other functions
        // that involve the Playwright scraping functionality.
        // ===============================================================
        private async Task<string> PlaywrightScraper(string url)
        {
            // Create a temporary list of products. This gets thrown out later.
            List<GameStopData> products = new List<GameStopData>();

            // Instituting a try/finally block in case of unforseen circumstances.
            try
            {

                // Calling ScrapProductsAsync to Get the product information.
                products = await ScrapeProductsAsync(url);

                // Throwing away the bad data.
                products = ThrowTrash(products);

                // Turning the data into JSON files.
                GameStopJSONFactory(products);

                // Retrieve the URL for the next page.
                string nextURL = await GetNextUrl(page);

                // Saving the next url to a JSON
                saveNextURL(nextURL);

                return nextURL;
            }
            finally
            {
                // Disposing of resources.
                await Disposal(browser);
            }
        }
    // ===============================================================
    // Load GameStop Progress
    // Purpose: To resume progress if the application closes, or if 
    // the appliction hasn't been executed at least once to start
    // initial http request to GameStop.
    // ===============================================================
    private string LoadGameStopProgress()
    {
            // Checking to make sure that the file exists that loads progress.
            if(File.Exists(gProgressFilePath))
            {
                // retrieve the url from the saved JSON file.
                string url = JsonConvert.DeserializeObject<string>(File.ReadAllText(gProgressFilePath));
                if (!string.IsNullOrWhiteSpace(url))
                {
                    return url;
                }
            }
            // If none of that works out then provide the original link.
            return "https://www.gamestop.com/video-games";
    }

// =================================================================
// END of Playwright Operations
// =================================================================

// =================================================================
// Start of SteamAPI Operations
// =================================================================

        // =================================================================
        // URL builder
        // Purpose: Builds the Steam URL based on the API key. Also sets the
        // maximum number of requests from steam with the last steam app
        // retrieved. Accepts the APIkey string as an argument, as well as
        // the lastAppId to see what the last entry is. The value can be null
        // to account for getting to the end of the list.
        // =================================================================
        private string URLBuilder(string APIkey, uint? lastAppId)
        {
            // Setting a maximum to the number of requested items from Steam.
            string inputJson = "{\"max_results\": 50000";

            // Checking to see if the last App ID has any value and isn't null.
            if(lastAppId.HasValue)
            {
                inputJson += ",\"last_appid\":" + lastAppId.Value;
            }

            // Tying up the JSON entry.
            inputJson += "}";

            // Build the request URL to the steam API.
            string url = "https://api.steampowered.com/IStoreService/GetAppList/v1/" +
                "?key=" + Uri.EscapeDataString(APIkey) + 
                "&input_json=" + Uri.EscapeDataString(inputJson);

            return url;
        }

        // =================================================================
        // App List Page
        // Purpose: This function is a helper which builds the actual Http
        // Request to Steam.
        // =================================================================
        private async Task<JObject> GetAppListPage(string APIkey, uint? lastAppId)
        {
            // Calling the URL builder
            string url = URLBuilder(APIkey, lastAppId);

            // Sending the HTTP request to Steam. Using for disposal.
            using (HttpResponseMessage response = await client.GetAsync(url))
            {
                // Ensuring that the response to the request is successful.
                response.EnsureSuccessStatusCode();

                // Reading and parsing the JSON response.
                string json = await response.Content.ReadAsStringAsync();

                JObject data = JObject.Parse(json);

                // Returning the parsed JSON.
                return data;
            }
        }

        // =================================================================
        // Convert the AppList to SteamApp Objects
        // Purpose: Convert the retrieved AppList JSON into usable SteamApp
        // Objects.
        // =================================================================

        private List<SteamApp> ConvertAppList(JArray apps)
        {
            // Creating the list of converted JSON applications
            List<SteamApp> convertedApps = new List<SteamApp>();

            // Read each application from the constructed JSON array.
            foreach(JToken app in apps)
            {
                SteamApp steamApp = new SteamApp();

                // Setting the AppId inside of the data object to the value in the JSON.
                steamApp.AppId = app["appid"].Value<uint>();

                // Setting the Name inside of the data object to the value in the JSON.
                steamApp.Name = app["name"] == null ? null : app["name"].Value<string>();

                // Adding the converted apps
                convertedApps.Add(steamApp);
            }
            return convertedApps;
        }

        private void SaveCatalog()
        {
            string jsonCatalog = JsonConvert.SerializeObject(steamApps);

            File.WriteAllText(catalogFilePath, jsonCatalog);
        }
        
        // =================================================================
        // AppList Retrieval Section 
        // Purpose: This section makes the retrieved information into a list
        // of SteamApp Objects. 
        // =================================================================
        private async Task<List<SteamApp>> GetAppList(string APIkey)
        {
            // Using the catalog lock so that one operation has access
            // at a time.
            await catalogLock.WaitAsync();

            // Ensuring the catalog lock is released.
            try
            {
                if(catalogLoaded)
                {
                    return steamApps;
                }
                // Creating the list of all apps.
                List<SteamApp> allApps = new List<SteamApp>();

                // Setting the lastAppId retrieved to null.
                uint? lastAppId = null;
                
                // used in the while loop to see if there are more results.
                bool hasMoreResults = true;

                // Continue retrieveing applications as long as steam has more results to give.
                while(hasMoreResults)
                {
                    // Retrieve one page of the appliction catalogue
                    JObject data = await GetAppListPage(APIkey, lastAppId);

                    // Extracting the application array from the Steam JSON response.
                    JArray apps = (JArray)data["response"]["apps"];

                    // Convert the JSON applications into SteamApp objects.
                    List<SteamApp> convertedApps = ConvertAppList(apps);

                    // Add the converted applications to the complete catalogue.
                    allApps.AddRange(convertedApps);

                    // Determine wheter Steam has more results.
                    JToken moreResults = data["response"]["have_more_results"];

                    // Checking whether Steam has indicated that additional application results aare available.
                    hasMoreResults = moreResults != null && moreResults.Value<bool>();

                    // Save the last App ID for the next request.
                    if(apps.Count > 0)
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

                // Save the completed catalogue
                SaveCatalog();

                return allApps;
            }
            finally
            {
                // Releasing the hold on the Catalogue.
                catalogLock.Release();
            }
        }
        // ================================================================
        // Saving the App details 
        // Purpose: Saving the app details obtained from the catalogue
        // Downloads and saves an applications JSON file.
        // ================================================================
        private async Task SaveAppDetails(uint appID, string appName) // Response status code does not indicate success: 429 (Too Many Requests).
        {
            // URL used to make the request to obtain the JSON information
            string url =
                "https://store.steampowered.com/api/appdetails" +
                "?appids=" + appID +
                "&cc=us&l=en";

            // Making the HTTP request
            using (HttpResponseMessage response = await client.GetAsync(url))
            {

                // Ensure that there was a response to the http request.
                response.EnsureSuccessStatusCode();

                // Reading the JSON returned content by Steam as a string.
                string json = await response.Content.ReadAsStringAsync();

                // Ensuring the team data directory exists before the saving the application information.
                Directory.CreateDirectory(steamDataDirectory);

                // Constructing the file path for the application's detailed JSON file.
                // The App ID is used as the filename.
                string filePath = Path.Combine(
                    steamDataDirectory,
                    appID + ".json"
                );

                // Writing the retrieved JSON information to the file.
                // Creates the file if it does not exist or overwrites it if it already exists.
                File.WriteAllText(filePath, json);
            }
        }

        //TODO: Recheck code past this point. Was ill and very tired when writing.

        // ================================================================
        // Load Saved Catalogue Section
        // Purpose: Loads the previously saved Steam application catalogue
        // from the JSON file so that it does not need to be downloaded again.
        // ================================================================
        private void LoadSavedCatalog()
        {
            // Check to see if a previously saved catalogue exists.
            if (File.Exists(catalogFilePath))
            {
                // Read the saved JSON catalogue.
                string json = File.ReadAllText(catalogFilePath);

                // Convert the JSON into SteamApp objects.
                List<SteamApp> savedApps =
                    JsonConvert.DeserializeObject<List<SteamApp>>(json);

                // Check whether the catalogue was successfully loaded.
                if (savedApps != null)
                {
                    steamApps = savedApps;
                    catalogLoaded = true;
                }
            }
        }

        // ================================================================
        // Ensure Catalogue Section
        // Purpose: Makes sure the Steam catalogue is loaded before another
        // operation attempts to use it.
        // ================================================================
        private async Task EnsureCatalogLoaded(string APIkey)
        {
            // Check to see if the catalogue has already been loaded.
            if (!catalogLoaded)
            {
                // Attempt to load the previously saved catalogue.
                LoadSavedCatalog();

                // If no saved catalogue was available, retrieve it from Steam.
                if (!catalogLoaded)
                {
                    await GetAppList(APIkey);
                }
            }
        }

        // ================================================================
        // Ensure App Details Section
        // Purpose: Checks whether the detailed JSON information for an
        // application already exists before downloading it.
        // ================================================================
        private async Task EnsureAppDetails(SteamApp app)
        {
            // Check to make sure the application exists and has a name.
            if (app == null || string.IsNullOrWhiteSpace(app.Name))
            {
                return;
            }

            // Construct the file path for the application's detailed JSON.
            string filePath = Path.Combine(
                steamDataDirectory,
                app.AppId + ".json"
            );

            // Check whether the detailed JSON file already exists.
            if (!File.Exists(filePath))
            {
                // Download and save the application's detailed information.
                await SaveAppDetails(app.AppId, app.Name);
            }
        }

        // ================================================================
        // Dowload Steam Games - Helper function for GetSteamGames
        // Purpose: Set the download process to start for matching results
        // ================================================================
        private async Task DownloadSteamGames(List<SteamApp> matchingApps)
        {
            foreach(SteamApp app in matchingApps)
            {
                // Lets the developer know which game is being downloaded
                Console.WriteLine("Downloading: " + app.Name);
                // Calling the JSON file saver.
                await SaveAppDetails(app.AppId, app.Name);

                // Letting the developer know that the game was successfully downloaded.
                Console.WriteLine("Successfully saved " + app.AppId + ".json");

                // Using the class variable to ask for 1 second between.
                await Task.Delay(TimeSpan.FromSeconds(RequestDelaySeconds));
            }
        }

        // ================================================================
        // Steam Game Search Section
        // Purpose: Searches the Steam application catalogue for games
        // matching the requested name and retrieves their detailed JSON.
        // ================================================================
        public async Task<List<SteamApp>> GetSteamGame(string gameName)
        {
            // Check whether the search input is empty.
            if (string.IsNullOrWhiteSpace(gameName))
            {
                return new List<SteamApp>();
            }

            // Giving the lock to search.
            await retrievalGate.WaitAsync();

            // Instituting the lock with try.
            try
            {
                // Ensure the Steam catalogue is available before searching.
                await EnsureCatalogLoaded(ApiKey);

                // Search the catalogue for applications matching the requested name.
                List<SteamApp> matchingApps = steamApps
                    .Where(app =>
                        !string.IsNullOrWhiteSpace(app.Name) &&
                        app.Name.IndexOf(
                            gameName,
                            StringComparison.OrdinalIgnoreCase
                        ) >= 0)

                    .OrderBy(app => app.Name.StartsWith(gameName, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                    .ThenBy(app => app.Name.Length) // Order by name length so most relevant search first
                    .Take(20) // Limit to 20 searches so it doesn't take forever
                    .ToList();

                // Create a list to hold the games that are missing their JSON files.
                List<SteamApp> missingApps = new List<SteamApp>();

                // Check each matching application for an existing JSON file.
                foreach (SteamApp app in matchingApps)
                {
                    // Searching the files.
                    string filePath = Path.Combine(
                        steamDataDirectory,
                        app.AppId + ".json"
                    );

                    // If the file doesn't exist already then.
                    if (!File.Exists(filePath))
                    {
                        missingApps.Add(app);
                    }
                }

                // Download the detailed JSON for every matching application.
                await DownloadSteamGames(missingApps);

                // Integrate any new or modified source files.
                await dataIntegration.UpdateGameDataAsync();

                // Return the matching Steam applications after their downloads finish.
                return matchingApps;
            }
            finally
            {
                // Releasing lock.
                retrievalGate.Release();
            }
        }

        // ================================================================
        // Save Progress Section
        // Purpose: Saves the current position of the background updater
        // so that the downloading process can resume later.
        // ================================================================
        private void SaveProgress()
        {
            // Write the current application index to the progress file.
            File.WriteAllText(
                progressFilePath,
                nextAppIndex.ToString()
            );
        }

        // ================================================================
        // Load Progress Section
        // Purpose: Restores the previous position of the background updater
        // from the saved progress file.
        // ================================================================
        private void LoadProgress()
        {
            // Check whether a progress file exists.
            if (File.Exists(progressFilePath))
            {
                // Variable used to temporarily store the saved application index.
                int savedIndex;

                // Attempt to convert the saved text into an integer.
                if (int.TryParse(
                    File.ReadAllText(progressFilePath),
                    out savedIndex))
                {
                    // Restore the application index, ensuring it is not negative.
                    nextAppIndex = Math.Max(0, savedIndex);
                }
            }
        }

        // ================================================================
        // Catalogue Detail Updater Section
        // Purpose: Downloads the detailed JSON information for Steam
        // applications in batches while maintaining the current progress.
        // ================================================================
        private async Task<bool> UpdateCatalogDetails(CancellationToken token)
        {

            // Track the number of applications processed in the current batch.
            int appsProcessed = 0;

            // Continue processing until the batch limit is reached.
            while (nextAppIndex < steamApps.Count && appsProcessed < BatchSize)
            {
                // Check whether the updater has been requested to stop.
                token.ThrowIfCancellationRequested();

                // Retrieve the current application from the catalogue.
                SteamApp app = steamApps[nextAppIndex];

                // Download the detailed JSON if it does not already exist.
                await EnsureAppDetails(app);

                // Move to the next application.
                nextAppIndex++;

                // Save the current updater position.
                SaveProgress();

                // Increase the number of applications processed.
                appsProcessed++;

                // Wait between individual application requests.
                if (appsProcessed < BatchSize && nextAppIndex < steamApps.Count)
                {
                    await Task.Delay(TimeSpan.FromSeconds(RequestDelaySeconds), token);
                }
            }
            return nextAppIndex < steamApps.Count;
        }

        // ================================================================
        // Stop Background Updater Section
        // Purpose: Stops the background detail downloader and releases
        // the resources associated with its cancellation process.
        // ================================================================
        public async Task StopBackgroundCatalogueUpdater()
        {
            // Check whether a cancellation source exists.
            if (updaterCancellation == null)
            {
                return;
            }

            // Store references to the current cancellation source and task.
            CancellationTokenSource cancellation = updaterCancellation;
            Task task = updaterTask;

            // Request the background updater to stop.
            cancellation.Cancel();

            // Use a try block to wait for the background task to finish.
            try
            {
                // Check whether a background task exists.
                if (task != null)
                {
                    // Wait for the updater to finish its cancellation process.
                    await task;
                }
            }
            // Handle the expected cancellation exception.
            catch (OperationCanceledException)
            {
                // The background updater was successfully stopped.
            }
            finally
            {
                // Dispose of the cancellation source.
                cancellation.Dispose();

                // Clear the class-level cancellation source.
                updaterCancellation = null;

                // Clear the class-level task reference.
                updaterTask = null;
            }
        }

        // =================================================================
        // END of SteamAPI Operations
        // =================================================================

        // ================================================================ 
        // Public Data Retrieval Control Function
        // ================================================================

        public async Task DataRetrievalAsync()
        {
            // Coordinated GameStop Retrieval.
            string gameStopUrl = LoadGameStopProgress();

            // Loading any progress that has already been made.
            LoadProgress();

            // Load the catalogue before beginning retrieval
            await retrievalGate.WaitAsync();

            // Try block for the locking mechanism.
            try
            {
                // Ensure that the catalog has already loaded in. This ensures that
                // the intial steam call has started.
                Console.WriteLine("DataRetrieval started");

                await EnsureCatalogLoaded(ApiKey);

                Console.WriteLine("Steam catalog loaded.");
                Console.WriteLine("Beginning Steam retrieval");
            }
            finally
            {
                // Releasing the lock so that operations return to normal.
                retrievalGate.Release();
            }


            // Steam still has additional data to grab.
            bool steamHasMore = true;

            // Track when the next Steam batch is allowed to begin.
            // Initialize it to the current time so the first bactch can start without having to wait.
            DateTime nextSteamBatch = DateTime.Now;

            while(steamHasMore || gameStopUrl != null)
            {
                // Steam retrieval
                if(steamHasMore && DateTime.Now >= nextSteamBatch)
                {

                    await retrievalGate.WaitAsync();

                    try
                    {
                        // Steam still has more games to grab.
                        steamHasMore = await UpdateCatalogDetails(CancellationToken.None);
                    }
                    finally
                    {
                        retrievalGate.Release();
                    }

                    // Integrate the newly retrieved Steam files.
                    await dataIntegration.UpdateGameDataAsync();

                    // Set the next steam batch time.
                    nextSteamBatch = DateTime.Now.Add(BatchInterval);

                }

                // Null in this instace means that there is no next page button.
                if(gameStopUrl != null)
                {
                    await retrievalGate.WaitAsync();

                    try
                    {
                        gameStopUrl = await PlaywrightScraper(gameStopUrl);
                    }
                    finally
                    {
                        retrievalGate.Release();
                    }

                    // Integrate the newly retrieved GameStop files.
                    await dataIntegration.UpdateGameDataAsync();

                    // If Playwright is finished, wait for Steam's next batch.
                    if(gameStopUrl == null && steamHasMore)
                    {
                        TimeSpan remaining = nextSteamBatch - DateTime.Now;

                        if(remaining > TimeSpan.Zero)
                        {
                            await Task.Delay(remaining);
                        }
                    }
                    
                }
            }

        }

        // =================================================================
        // Constructor
        // =================================================================

        public DataRetrieval(DataIntegration dataIntegration)
        {
            // Assign the DataIntegration instance.
            this.dataIntegration = dataIntegration ?? throw new ArgumentNullException(nameof(dataIntegration));

            // =================================================================
            // Steam Defintions
            // =================================================================

            client = new HttpClient();

            // Initializing the APIkey
            ApiKey = "FFD6CDF82914056731409CE473D539F4";

            // File Paths for Steam.


            // This is the file path for the directory
            steamDataDirectory = Path.Combine(
                Directory.GetParent(
                    AppDomain.CurrentDomain.BaseDirectory
                    ).Parent.FullName,
                "SteamData"
                );

            // Creating the directory if it doesn't already exist.
            Directory.CreateDirectory(steamDataDirectory);

            // This is the file path for the entire catalog
            catalogFilePath = Path.Combine(
                steamDataDirectory,
                "steam_catalog.json"
                );

            // This is the file path for the current progress of downloading.
            progressFilePath = Path.Combine(
                steamDataDirectory,
                "steam_progress.txt"
                );

            // =================================================================
            // Directory and FilePath Creation for Playwright
            // =================================================================

            // Creating the directory path for GameStopData.
            gameStopDataDirectory = Path.Combine(
                Directory.GetParent(
                    AppDomain.CurrentDomain.BaseDirectory
                    ).Parent.FullName,
                "GameStopData"
                );

            // Creating the directory if it doesn't already exists 
            Directory.CreateDirectory(gameStopDataDirectory);

            // Saving the href value of the next page to a json.
            gProgressFilePath = Path.Combine(
                gameStopDataDirectory,
                "gamestop_progress.json"
                );

        }
    }
}
