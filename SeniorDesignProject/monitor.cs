using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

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


            string databaseFolder = Path.Combine(
            Directory.GetParent(
                AppDomain.CurrentDomain.BaseDirectory
                ).Parent.FullName,
            "Databases"
            );

            Directory.CreateDirectory(databaseFolder);


            string[] fileArray = Directory.GetFiles(databaseFolder, "*db");

            for(int i = 0; i < fileArray.Length; i++)
            {
                string path = Path.GetFileNameWithoutExtension(fileArray[i]);

                DatabaseTool db = new DatabaseTool(path);


                databases.Add(db);
                databaseNames.Add(path);

            }
        }


        public void addDatabase(DatabaseTool database, string databaseName)
        {
            if (!databaseNames.Contains(databaseName))
            {
                databases.Add(database);
                databaseNames.Add(databaseName);
            }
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

        public DatabaseTool getOrCreateDatabase(string databaseName)
        {
            int index = databaseNames.FindIndex(
                name => string.Equals(
                    name,
                    databaseName,
                    StringComparison.OrdinalIgnoreCase
                )
            );

            // Database already exists and is connected
            if (index >= 0)
            {
                return databases[index];
            }

            // Otherwise, create a new database
            DatabaseTool db = new DatabaseTool(databaseName);

            databases.Add(db);
            databaseNames.Add(databaseName);

            return db;
        }





    }
}
