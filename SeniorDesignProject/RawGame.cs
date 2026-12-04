using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SeniorDesignProject
{
    public class RawGame
    {
        // Unique RAWG game identifier.
        public int ID { get; set; }
        // Name of the game.
        public string Name { get; set; }
        // URL-friendly version of the game's name
        public string Slug { get; set; }
        // Original Release date.
        public string Released { get; set; }
        // URL of the game's background image.
        public string BackgroundImage { get; set; }
        // RAWG's user ratings
        public double Rating { get; set; }
        // Metacritic score, if available.
        public int? Metacritic { get; set; }
    }
}
