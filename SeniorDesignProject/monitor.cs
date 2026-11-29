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
        public List<String> databaseNames;
        public List<GameInstance> games;

        public monitor()
        {
            // Need a way to initalize the data based on if there is already a database that exists
            // Could either check the existing databases or have some kind of temp file that has the names
            // of the databases
            databases = new List<DatabaseTool>();
            databaseNames = new List<string>();
            games = new List<GameInstance>();
        }


        public void addDatabase(DatabaseTool database, string databaseName)
        {
            databases.Add(database);
            databaseNames.Add(databaseName);
        }

        public void removeDatabase(DatabaseTool database, string databaseName)
        {
            databases.Remove(database);
            databaseNames.Remove(databaseName);
        }


        public void getDatabaseGames(DatabaseTool database)
        {
            games = database.getAllGames();
        }







    }
}
