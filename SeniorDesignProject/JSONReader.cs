using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime;
using System.Runtime.Remoting.Messaging;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace SeniorDesignProject
{
    internal class JSONReader
    {
        // Shared DataIntegration instance.
        private readonly DataIntegration dataIntegration;

        // Constructor
        public JSONReader(DataIntegration dataIntegration)
        {
            this.dataIntegration = dataIntegration ?? throw new ArgumentNullException(nameof(dataIntegration));

        }

        public GameInstance GetGame(int gameID)
        {
            // Retrieve the integrated JSON file.
            string jsonData = dataIntegration.ReadIntegratedGameJson(gameID);

            // Check to see if the file was found.
            if(string.IsNullOrWhiteSpace(jsonData))
            {
                return null;
            }

            // Convert the JSON into an IntegratedGameData object.
            IntegratedGameData gameData = JsonConvert.DeserializeObject<IntegratedGameData>(jsonData);

            // Check wheter the JSON was successfully converted.
            if(gameData == null)
            {
                return null;
            }

            // Create the GameInstance object.
            GameInstance game = new GameInstance(
                gameData.Name ?? string.Empty,
                gameData.LowestPrice ?? 0m,
                gameData.Description,
                gameData.BackgroundImage,
                gameData.BestStore,
                gameData.AveragePrice ?? 0m,
                gameData.CurrentPrice ?? 0m,
                gameData.Screenshot,
                gameData.GameArt
                );

            return game;
        }
    }
}
