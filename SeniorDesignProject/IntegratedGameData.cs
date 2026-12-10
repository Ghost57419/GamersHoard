using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SeniorDesignProject
{
    internal class IntegratedGameData
    {
        // Contains the name value of the game.
        public string Name { get; set; }

        // Contains the platforms that support the game.
        public string Platforms { get; set; }

        // Contains the Steam Price.
        public decimal? SteamPrice { get; set; }

        // Contains the GameStop Price.
        public decimal? GameStopPrice { get; set; }

        // Calculated Data determined in merger
        public decimal? LowestPrice { get; set; }

        public string BestStore { get; set; }

        public decimal? AveragePrice { get; set; }

        public decimal? CurrentPrice { get; set; }

        // Fields that matter to both RAWG and Steam.
        public string Description { get; set; }
        public string BackgroundImage { get; set; }
        public string Screenshot { get; set; }
        public string GameArt { get; set; }

        // True when steam lists game as free (null = unkown)
        public bool? IsFree { get; set; }
    }
}
