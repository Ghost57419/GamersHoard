using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Data.Sqlite;
using System.Diagnostics;
// GamersHoard\SeniorDesignProject\bin\x64\Debug
// File location to error logging and location of database


namespace SeniorDesignProject
{
    internal class DatabaseTool
    {

        private SqliteConnection dbConnection;
        private string errorLog = "error.log";
        private string tableName;
        private bool delete = false;

        // An overloaded constructor meant to be called at the creation of a database
        public DatabaseTool(string DatabaseName)
        {
            tableName = DatabaseName;

            string databaseFolder = Path.Combine(
            Directory.GetParent(
                AppDomain.CurrentDomain.BaseDirectory
                ).Parent.FullName,
            "Databases"
            );

            
            // Construct database file path
            string databasePath = Path.Combine(
                databaseFolder,
                $"{DatabaseName}.db"
            );

            // Check if database exists
            bool databaseExists = File.Exists(databasePath);

            // Connect to database
            dbConnection = new SqliteConnection(
                $"Data Source={databasePath};Pooling=False"
            );

            try
            {
                dbConnection.Open();

                if (!databaseExists)
                {
                    // Only create the table for a brand-new database
                    createTable(DatabaseName);

                    Console.WriteLine("Created new database: " + DatabaseName);
                }
                else
                {
                    StackTrace stackTrace = new StackTrace(true);

                    Console.WriteLine("==================================");
                    Console.WriteLine("DATABASE CONSTRUCTOR CALLED");
                    Console.WriteLine("Database Name: " + DatabaseName);
                    Console.WriteLine("Call Stack:");

                    Console.WriteLine(stackTrace.ToString());

                    Console.WriteLine("==================================");
                }
            }
            catch (Exception error)
            {
                logInfo(DateTime.Now.ToString() + error.ToString());

                dbConnection?.Dispose();

                throw;
            }
        }


        private void createTable(string databaseName)
        {

            // NEED TO FIX LATER, GAMES should be the name of the database
            string sql = $@"
            CREATE TABLE IF NOT EXISTS {databaseName} (
                GameID INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL UNIQUE,
                LowestPrice REAL,
                Description TEXT,
                Image TEXT,
                BestStore TEXT,
                AveragePrice REAL,
                CurrentPrice REAL,
                Screenshot TEXT,
                GameArt TEXT
            );";

            using (SqliteCommand cmd = new SqliteCommand(sql, dbConnection))
            {
                cmd.ExecuteNonQuery();
            }
        }


        // Logger function for debugging
        private void logInfo(string message)
        {
            Console.WriteLine("Logging error: " + message);
            message += "\n";
            // Open the file and write the message to it
            if (!File.Exists(errorLog))
            {
                File.WriteAllText(errorLog, message);   // Creates the file
            }
            else
            {
                File.AppendAllText(errorLog, message);
            }
        }


        public void addEntry(GameInstance game)
        {
            if (dbConnection == null ||
            dbConnection.State != System.Data.ConnectionState.Open)
            {
                throw new InvalidOperationException(
                    "Database connection is not open."
                );
            }

            string sql = $@"
            INSERT OR IGNORE INTO {tableName}
            (Name, LowestPrice, Description, Image, BestStore,
             AveragePrice, CurrentPrice, Screenshot, GameArt)
            VALUES
            (@name, @lowestPrice, @description, @image, @bestStore,
             @averagePrice, @currentPrice, @screenshot, @gameart);";

            using (SqliteCommand cmd = new SqliteCommand(sql, dbConnection))
            {
                cmd.Parameters.AddWithValue("@name", game.Name);
                cmd.Parameters.AddWithValue("@lowestPrice", game.LowestPrice);
                cmd.Parameters.AddWithValue("@description", (object)game.Description ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@image", (object)game.Image ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@bestStore", (object)game.BestStore ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@averagePrice", game.AveragePrice);
                cmd.Parameters.AddWithValue("@currentPrice", game.CurrentPrice);
                cmd.Parameters.AddWithValue("@screenshot", (object)game.Screenshot ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@gameart", (object)game.GameArt ?? DBNull.Value);

                int rowsAffected = cmd.ExecuteNonQuery();

                Console.WriteLine(
                    $"Attempted to insert: {game.Name} | " +
                    $"Database: {tableName} | " +
                    $"Rows affected: {rowsAffected}"
                );
            }
        }

        public void removeEntry(string game)
        {
            string commandRemoveElement = $"DELETE FROM {tableName} WHERE Name = \'{game}\';";

            using (SqliteCommand cmd = new SqliteCommand(commandRemoveElement, dbConnection))
            {
                cmd.ExecuteNonQuery();
                Console.WriteLine("Removed an element");
            }
        }


        // Might want a safety net to stop possible malicious code
        public void deleteDatabase()
        {
            //string commandDelete = $"DROP TABLE IF EXISTS {tableName};";

            //using (SqliteCommand cmd = new SqliteCommand(commandDelete, dbConnection))
            //{
            //    cmd.ExecuteNonQuery();
            //}

            string databaseFolder = Path.Combine(
            Directory.GetParent(
                AppDomain.CurrentDomain.BaseDirectory
                ).Parent.FullName,
            "Databases"
            );


            // Construct database file path
            string databasePath = Path.Combine(
                databaseFolder,
                $"{tableName}.db"
            );

            if (dbConnection != null)
            {
                dbConnection.Close();
                dbConnection.Dispose();
                dbConnection = null;
            }

            try
            {
                File.Delete(databasePath);
            }
            catch 
            { 
                logInfo("Failed to delete database: " + databasePath); 
            }


        }


        // This would not return a string but return the game instance itself
        public GameInstance getGame(string gameName)
        {
            GameInstance game = null;   // Default value

            string commandRemoveElement = $"SELECT * FROM {tableName} WHERE Name = {gameName};";

            using (SqliteCommand cmd = new SqliteCommand(commandRemoveElement, dbConnection))
            {
                var reader = cmd.ExecuteReader();
                Console.WriteLine("Attempting to find element");

                if (reader.HasRows)
                {
                    while (reader.Read())
                    {
                        game.Name = reader.GetString(0);
                        game.LowestPrice = reader.GetDecimal(1);
                        game.Description = reader.GetString(2);
                        game.Image = reader.GetString(3);
                        game.BestStore = reader.GetString(4);
                        game.AveragePrice = reader.GetDecimal(5);
                    }
                }


            }

            return game;

        }



        public List<GameInstance> getAllGames()
        {
            List<GameInstance> games = new List<GameInstance>();

            string sql = $"SELECT * FROM {tableName};";

            using (SqliteCommand cmd = new SqliteCommand(sql, dbConnection))
            using (SqliteDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    GameInstance game = new GameInstance(
                        reader.IsDBNull(1) ? "" : reader.GetString(1),
                        reader.IsDBNull(2) ? 0m : Convert.ToDecimal(reader.GetDouble(2)),
                        reader.IsDBNull(3) ? "" : reader.GetString(3),
                        reader.IsDBNull(4) ? "" : reader.GetString(4),
                        reader.IsDBNull(5) ? "" : reader.GetString(5),
                        reader.IsDBNull(6) ? 0m : Convert.ToDecimal(reader.GetDouble(6)),
                        reader.IsDBNull(7) ? 0m : Convert.ToDecimal(reader.GetDouble(7)),
                        reader.IsDBNull(8) ? "" : reader.GetString(8),
                        reader.IsDBNull(9) ? "" : reader.GetString(9)
                    );

                    games.Add(game);

                    Console.WriteLine(game.Name);
                }
            }
            return games;
        }

    }
}