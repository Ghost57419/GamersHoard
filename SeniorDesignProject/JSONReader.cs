using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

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
        public GameInstance getGSGame(string Name)
        {
            // Defining the path to the file.
            string filePath = Name + ".json";
            GameInstance game = null;

            // Look in this directory.
            string folderPath = Path.Combine(
            Directory.GetParent(
                AppDomain.CurrentDomain.BaseDirectory
                ).Parent.FullName,
            "GameStopData"
            );

            // 
            filePath = Path.Combine(folderPath, filePath);

            // Check if the file exists.
            if (File.Exists(filePath))
            {
                Console.WriteLine(filePath + " exists");
            }
            else
            {
                Console.WriteLine("File does not exists");
                return game;
            }

            // Since the file exists by this point it is safe to read.
            string jsonData = File.ReadAllText(filePath);

            JObject gameData = JObject.Parse(jsonData);

            JToken data = gameData;

            // Verify that JSON has a GameSName
            if (data["GameSName"] == null)
            {
                return game;
            }

            // Extract the name of the game
            string GSname = (string)data["GameSName"];

            // Extract the GameStop Price
            decimal GSPrice = (decimal)data["GameSPrice"];

            // Separating the Title from the Platform.
            // Using the last location of " - " in case game titles have hypens.
            int separatorIndex = GSname.LastIndexOf(" - ");

            // Save the title and platform.
            string name = GSname.Substring(0, separatorIndex);
            // plus 3 here for " - "
            string platform = GSname.Substring(separatorIndex + 3);

            // Print Info for developer
            Console.WriteLine("Title: " + name);
            Console.WriteLine("Platform: " + platform);

            // Creating GameInstance
            game = new GameInstance(
                name,               
                GSPrice,
                null,
                null,
                "GameStop",
                0m,
                GSPrice,
                null,
                null
                );
            return game;
        }
    }
}
