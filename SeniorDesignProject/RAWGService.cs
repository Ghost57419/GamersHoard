using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace SeniorDesignProject
{

    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Newtonsoft.Json.Linq;

    public class RawgService
    {
        private readonly HttpClient client;
        private readonly string apiKey;

        public RawgService(string rawgAPIkey)
        {
            apiKey = rawgAPIkey;
            client = new HttpClient();
        }

        // Search for games using their names.
        public async Task<List<RawGame>> SearchGamesAsync(
            string searchTerm,
            int pageSize = 10)
        {
            List<RawGame> games = new List<RawGame>();

            string url =
                "https://api.rawg.io/api/games" +
                "?key=" + Uri.EscapeDataString(apiKey) +
                "&search=" + Uri.EscapeDataString(searchTerm) +
                "&page_size=" + pageSize;

            HttpResponseMessage response = await client.GetAsync(url);

            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();

            JObject data = JObject.Parse(json);

            JArray results = data["results"] as JArray;

            if (results == null)
            {
                return games;
            }
            // Problem child
            foreach (JToken item in results)
            {
                RawGame game = new RawGame();

                game.ID = item.Value<int>("id");
                game.Name = item.Value<string>("name");

                game.Slug = item.Value<string>("slug");

                game.Released = item.Value<string>("released");

                game.BackgroundImage = item.Value<string>("background_image");

                game.Rating = item.Value<double?>("rating") ?? 0.0;

                game.Metacritic = item.Value<int?>("metacritic");

                games.Add(game);
            }

            return games;
        }

        // Retrieve the complete JSON information for one game.
        public async Task<string> GetGameDetailsAsync(int rawgID)
        {
            string url =
                "https://api.rawg.io/api/games/" +
                rawgID +
                "?key=" + Uri.EscapeDataString(apiKey);

            HttpResponseMessage response = await client.GetAsync(url);

            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();

            return json;
        }

        // Save the complete JSON response to a file.
        public async Task SaveGameDetailsAsync(int rawgID)
        {

            // Locate the project directory.
            DirectoryInfo projectDirectory =
                Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent;

            string folderPath = Path.Combine(
                projectDirectory.FullName,
                "RAWGData"
            );

            Directory.CreateDirectory(folderPath);

            string filePath = Path.Combine(
                folderPath,
                rawgID + ".json"
            );

            // Check if the RAWG JSON file already exists.
            if(File.Exists(filePath))
            {
                return;
            }

            string json = await GetGameDetailsAsync(rawgID);

            File.WriteAllText(filePath, json);
        }
    }
}
