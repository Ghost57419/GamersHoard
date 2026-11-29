using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SeniorDesignProject
{
    internal class monitor
    {
        // Class to keep track of all the needed data we will be managing
        public List<DatabaseTool> databases;

        public List<GameInstance> games;

        public monitor()
        {
            // Need a way to initalize the data based on if there is already a database that exists
            databases = new List<DatabaseTool>();
            games = new List<GameInstance>();
        }







    }
}
