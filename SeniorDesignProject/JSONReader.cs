using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Runtime;

namespace SeniorDesignProject
{
    internal class JSONReader
    {
        public GameInstance getSteamGame(string GameID)
        {
            string filePath = GameID + ".json";
            GameInstance game = null;
            // Check if file exists

            string folderPath = Path.Combine(
            Directory.GetParent(
                AppDomain.CurrentDomain.BaseDirectory
                ).Parent.FullName,
            "SteamData"
            );

            filePath = Path.Combine(folderPath, filePath);


            if (File.Exists(filePath))
            {
                Console.WriteLine(filePath + " exists");
            }
            else
            {
                Console.WriteLine("File does not exist");
                return game;
            }

            // Read file data and store within a game instance

            string jsonData = File.ReadAllText(filePath);

            JObject gameData = JObject.Parse(jsonData);

            JToken appdata = gameData[GameID];

            if (appdata == null)
            {
                return game;
            }


            JToken data = appdata["data"];


            game = new GameInstance(
                (string)data["name"],
                ((decimal?)data["price_overview"]?["final"] ?? 0m) / 100m,
                (string)data["short_description"],
                (string)data["header_image"],
                "Steam",
                ((decimal?)data["price_overview"]?["final"] ?? 0m) / 100m,
                ((decimal?)data["price_overview"]?["final"] ?? 0m) / 100m,
                (string)data["screenshots"]?[0]?["path_full"],
                (string)data["background"]
                );


            return game;
        }
        public GameInstance getRawgGame(string GameID)
        {
            string filePath = GameID + ".json";

            GameInstance game = null;

            // Locate the RAWGData folder.
            string folderPath = Path.Combine(
                Directory.GetParent(
                    AppDomain.CurrentDomain.BaseDirectory
                ).Parent.FullName,
                "RAWGData"
            );

            filePath = Path.Combine(folderPath, filePath);

            // Check if file exists.
            if (File.Exists(filePath))
            {
                Console.WriteLine(filePath + " exists");
            }
            else
            {
                Console.WriteLine("File does not exist");
                return game;
            }

            // Read file data.
            string jsonData = File.ReadAllText(filePath);

            JObject gameData = JObject.Parse(jsonData);

            // Retrieve the game information.
            JToken data = gameData;

            // Verify that the JSON contains a game ID.
            if (data["id"] == null)
            {
                return game;
            }

            // Extract game information.
            string name = (string)data["name"];

            string description = (string)(
                data["description_raw"] ?? data["description"]
            );

            string backgroundImage = (string)data["background_image"];

            string additionalImage = (string)data["background_image_additional"];

            // Create the GameInstance.
            game = new GameInstance(
                name,
                0m,
                description,
                backgroundImage,
                "RAWG",
                0m,
                0m,
                null,
                additionalImage
            );

            return game;
        }
        // TODO: Reading the GameStop JSON files.
    }
}
