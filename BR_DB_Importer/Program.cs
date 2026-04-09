using Hydra.Model.BusinessReg;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoInterface;
using MongoInterface.Service;
using Newtonsoft.Json;

namespace BR_DB_Importer
{
    internal class Program
    {
        private static MongoDbSettings mongoSettings = new MongoDbSettings
        {
            ConnectionString = "mongodb://localhost:27017/",
            DatabaseName = "DBNAME"
        };

        private static MongoRepository<Business_Registry_URL> mongoBusinessRegistry =
            new MongoRepository<Business_Registry_URL>(mongoSettings);
        
        private static MongoRepository<Business_Registry_Data> mongoBusiness =
            new MongoRepository<Business_Registry_Data>(mongoSettings);

        static async Task Main(string[] args)
        {
            Console.WriteLine("Database Tool for Business Registry");
            Console.WriteLine("1. Import from no_dupe_data.json");
            Console.WriteLine("2. Reset all claim times and scrap states");
            Console.WriteLine("3. upload data to db");
            Console.WriteLine("4. Exit");
            Console.Write("Select option (1-3): ");

            string choice = Console.ReadLine();

            switch (choice)
            {
                case "1":
                    await ImportFromJson();
                    break;
                case "2":
                    await ResetClaimData();
                    break;
                case "3":
                    await UploadData();
                    break;
                case "4":
                    Console.WriteLine("Exiting...");
                    return;
                default:
                    Console.WriteLine("Invalid option selected.");
                    break;
            }

            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }

        private static async Task UploadData()
        {
            string filePath = "output.json";
            Console.WriteLine("Reading JSON file...");
            string jsonContent = await File.ReadAllTextAsync(filePath);

            List<Business_Registry_Data> businesses = JsonConvert.DeserializeObject<List<Business_Registry_Data>>(jsonContent);


            foreach (var business in businesses)
            {
                business.Id = new ObjectId();
            }
            
            await mongoBusiness.InsertManyAsync(businesses);
        }
        

        private static async Task ImportFromJson()
        {
            try
            {
                string filePath = "no_dupe_data.json";

                if (!File.Exists(filePath))
                {
                    Console.WriteLine($"File {filePath} not found. Please ensure the file exists in the application directory.");
                    return;
                }

                Console.WriteLine("Reading JSON file...");
                string jsonContent = await File.ReadAllTextAsync(filePath);

                List<Business_Registry_URL> businesses = JsonConvert.DeserializeObject<List<Business_Registry_URL>>(jsonContent);

                if (businesses == null || businesses.Count == 0)
                {
                    Console.WriteLine("No data found in JSON file.");
                    return;
                }

                Console.WriteLine($"Found {businesses.Count} businesses in JSON file.");
                Console.WriteLine("Processing import...");

                int inserted = 0;
                int updated = 0;

                foreach (var business in businesses)
                {
                    var existingBusiness = mongoBusinessRegistry.FindOne(x => x.URL == business.URL);

                    if (existingBusiness != null)
                    {
                        existingBusiness.Name = business.Name;
                        existingBusiness.Permit = business.Permit;
                        existingBusiness.URL = business.URL;

                        await mongoBusinessRegistry.ReplaceOneAsync(existingBusiness);
                        updated++;

                        Console.WriteLine($"Updated: {business.Name}");
                    }
                    else
                    {
                        business.Scrap_State = State.Unclaimed;
                        business.Claimed_Time = 0;

                        await mongoBusinessRegistry.InsertOneAsync(business);
                        inserted++;

                        Console.WriteLine($"Inserted: {business.Name}");
                    }
                }

                Console.WriteLine($"\nImport completed:");
                Console.WriteLine($"- Inserted: {inserted} new records");
                Console.WriteLine($"- Updated: {updated} existing records");
                Console.WriteLine($"- Total processed: {businesses.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during import: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }

        private static async Task ResetClaimData()
        {
            try
            {
                Console.WriteLine("Resetting all claim times and scrap states...");

                var filter = Builders<Business_Registry_URL>.Filter.Empty;

                var update = Builders<Business_Registry_URL>.Update
                    .Set(x => x.Claimed_Time, 0)
                    .Set(x => x.Scrap_State, State.Unclaimed);

                var result = await mongoBusinessRegistry.UpdateManyAsync(filter, update);

                Console.WriteLine($"Reset completed:");
                Console.WriteLine($"- Documents matched: {result.MatchedCount}");
                Console.WriteLine($"- Documents modified: {result.ModifiedCount}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during reset: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }
    }

    public static class MongoRepositoryExtensions
    {
        public static IMongoCollection<TDocument> Collection<TDocument>(this MongoRepository<TDocument> repository)
            where TDocument : MongoInterface.Helper.IDocument
        {
            var field = typeof(MongoRepository<TDocument>)
                .GetField("_collection", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return (IMongoCollection<TDocument>)field.GetValue(repository);
        }
    }
}
