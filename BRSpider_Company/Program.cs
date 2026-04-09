using Hydra.Model.BusinessReg;
using Hydra.Scrapper.Lib;
using MongoDB.Driver;
using MongoInterface;
using System.Diagnostics;

namespace BRSpider2
{
    internal class Program
    {
        public static HttpClient client = new HttpClient();
        public static Settings settings = new Settings();
        public static Stopwatch stopwatch = new Stopwatch();
        public static int Current = 1;
        public static MongoDbSettings MDsettings = new MongoInterface.MongoDbSettings { ConnectionString = "mongodb://localhost:27017/", DatabaseName = "HydraCentral" };
        public static MongoInterface.Service.MongoRepository<Business_Registry_URL> mongoBusinessRegistry = new MongoInterface.Service.MongoRepository<Business_Registry_URL>(MDsettings);

        static async Task Main(string[] args)
        {
            Startup();
            await Start();

            WriteColoredLine("Application completed successfully!", ConsoleColor.Green);
            Console.ReadKey();
        }

        public static async Task Start()
        {
            WriteHeader("STARTING SCRAPING OPERATION");

            //get unix timestamp from 20 mins ago
            long unixTimestamp = DateTimeOffset.Now.AddMinutes(-20).ToUnixTimeSeconds();

            ///get data thats unclaimed and
            ///data thats claimed for more then 20 mins
            ///and data thats not finished
            var filter = Builders<Business_Registry_URL>.Filter.And(
                         Builders<Business_Registry_URL>.Filter.Or(
                         Builders<Business_Registry_URL>.Filter.Eq("Scrap_State", State.Unclaimed),
                         Builders<Business_Registry_URL>.Filter.And(
                         Builders<Business_Registry_URL>.Filter.Eq("Scrap_State", State.Claimed),
                         Builders<Business_Registry_URL>.Filter.Lt("Claimed_Time", unixTimestamp)
                         )),
                        Builders<Business_Registry_URL>.Filter.Ne("Scrap_State", State.Finished));

            WriteColoredLine($"Filter configured for documents older than {DateTimeOffset.FromUnixTimeSeconds(unixTimestamp):yyyy-MM-dd HH:mm:ss}", ConsoleColor.Cyan);

            while (true)
            {
                WriteColoredLine($"\n[BATCH {Current}] Searching for documents to process...", ConsoleColor.Yellow);

                List<Business_Registry_URL> documents = mongoBusinessRegistry.Find(filter, 128).ToList();

                if (documents == null || documents.Count == 0)
                {
                    WriteColoredLine("No more documents found. Pausing for 5 minutes...", ConsoleColor.Red);
                    //await Telegram.SendMsg($"{settings.NickName} cant find anymore chunks. pausing for 5 mins before looking for more chunks");

                    WriteCountdown(300); // 5 minutes countdown
                    continue;
                }

                WriteColoredLine($"Found {documents.Count} documents to process", ConsoleColor.Green);

                WriteColoredLine("Claiming documents...", ConsoleColor.Magenta);
                foreach (var item in documents)
                {
                    item.Scrap_State = State.Claimed;
                    item.Claimed_Time = DateTime.UnixEpoch.Ticks;
                    await mongoBusinessRegistry.ReplaceOneAsync(item);
                }
                WriteColoredLine("All documents claimed successfully", ConsoleColor.Green);

                //send docs over to be scrapped. each user has 20 mins to finish a batch of 128 docs 
                await Scrap(documents);

                //upload to tele and delete 
                //await Telegram.UploadFileAsync($"{settings.NickName}_{Current}.bsn.txt");
                //File.Delete($"{settings.NickName}_{Current}.bsn.txt");

                Current = Current + 1;

                WriteColoredLine("down for 5 seconds...", ConsoleColor.Blue);
                await Helper.DelayAsync(5);
            }

            await Telegram.SendMsg($"{settings.NickName} finished scrapping");
        }

        public static async Task Scrap(List<Business_Registry_URL> businessList)
        {
            WriteHeader($"PROCESSING {businessList.Count} BUSINESSES");

            double delay = settings.Delay;
            int successCount = 0;
            int processedCount = 0;
            int errorCount = 0;

            stopwatch.Restart();

            foreach (var item in businessList)
            {
                processedCount++;
                WriteProgress(processedCount, businessList.Count, item.Name);

                bool taskResult = await GetHtml(item);

                if (taskResult)
                {
                    successCount++;
                    WriteColoredLine($"✓ Success ({successCount} consecutive)", ConsoleColor.Green);
                }
                else
                {
                    errorCount++;
                    WriteColoredLine($"✗ Failed (Total errors: {errorCount})", ConsoleColor.Red);
                }

                #region intelligent delay system
                if (taskResult)
                {
                    if (successCount >= 5)
                    {
                        if (delay > 0.5)
                        {
                            delay -= 0.5;
                            WriteColoredLine($"Delay reduced to {delay}s (good performance)", ConsoleColor.Green);
                        }
                        successCount = 0; 
                    }
                }
                else
                {
                    delay += 0.5;
                    WriteColoredLine($"Delay increased to {delay}s (due to failure)", ConsoleColor.Yellow);
                    successCount = 0; 
                }

                if (delay < settings.Delay)
                { delay = settings.Delay; }

                if (processedCount < businessList.Count) 
                {
                    WriteColoredLine($"Waiting {delay}s...", ConsoleColor.DarkGray);
                    await Helper.DelayAsync(delay);
                }
                #endregion
            }

            stopwatch.Stop();
            TimeSpan elapsedTime = stopwatch.Elapsed;
            string formattedTime = string.Format("{0:D2}h {1:D2}m {2:D2}s",
                                   elapsedTime.Hours, elapsedTime.Minutes, elapsedTime.Seconds);

            WriteCompletionSummary(businessList.Count, formattedTime, errorCount);

            await Telegram.SendMsg($"{settings.NickName} finished scrapping {businessList.Count} within {formattedTime}");
        }

        public static async Task<bool> GetHtml(Business_Registry_URL business)
        {
            try
            {
                using (var request = new HttpRequestMessage(new HttpMethod("GET"), $"https://business.egov.mv{business.URL}"))
                {
                    request.Headers.TryAddWithoutValidation("authority", "business.egov.mv");
                    request.Headers.TryAddWithoutValidation("accept", "*/*");
                    request.Headers.TryAddWithoutValidation("accept-language", "en-US,en;q=0.9");
                    request.Headers.TryAddWithoutValidation("origin", "https://business.egov.mv");
                    request.Headers.TryAddWithoutValidation("referer", "https://business.egov.mv/BusinessRegistry");
                    request.Headers.TryAddWithoutValidation("sec-ch-ua", "\"Not?A_Brand\";v=\"8\", \"Chromium\";v=\"108\", \"Google Chrome\";v=\"108\"");
                    request.Headers.TryAddWithoutValidation("sec-ch-ua-mobile", "?0");
                    request.Headers.TryAddWithoutValidation("sec-ch-ua-platform", "\"Windows\"");
                    request.Headers.TryAddWithoutValidation("sec-fetch-dest", "empty");
                    request.Headers.TryAddWithoutValidation("sec-fetch-mode", "cors");
                    request.Headers.TryAddWithoutValidation("sec-fetch-site", "same-origin");
                    request.Headers.TryAddWithoutValidation("user-agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/108.0.0.0 Safari/537.36");
                    request.Headers.TryAddWithoutValidation("x-requested-with", "XMLHttpRequest");

                    var response = await client.SendAsync(request);
                    string data = await response.Content.ReadAsStringAsync();

                    WRITE(data, $"{settings.NickName}_{Current}.bsn.txt");

                    if (response.IsSuccessStatusCode)
                    {
                        business.Scrap_State = State.Finished;
                        await mongoBusinessRegistry.ReplaceOneAsync(business);
                        return true;
                    }

                    WriteColoredLine($"HTTP Error: {response.StatusCode}", ConsoleColor.Red);
                    WriteColoredLine(data, ConsoleColor.DarkRed);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Helper.Log($"error on search {business.Name}");
                Helper.Log(ex.StackTrace);
                WriteColoredLine($"Exception: {ex.Message}", ConsoleColor.Red);
                //await Telegram.ErrorRepoting($"error on search {business.Name}\n{ex.Message}");
                return false;
            }
        }

        public static void WRITE(string data, string filename)
        {
            var base64 = Helper.Base64Encode(data);
            File.AppendAllText($"{filename}", base64 + "\n");
        }

        private static void Startup()
        {
            Console.Clear();
            WriteHeader("BUSINESS REGISTRY SCRAPPER v2.0");

            WriteColoredLine($"Log file: {Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log.txt")}", ConsoleColor.Gray);

            if (!File.Exists(Helper.Ini.file))
            {
                WriteColoredLine("WARNING: SETTINGS FILE IS MISSING", ConsoleColor.Red);
                return;
            }

            try
            {
                WriteColoredLine("Loading configuration...", ConsoleColor.Cyan);
                settings.ChatID = Helper.Ini.LoadConfig("ChatID");
                settings.BotToken = Helper.Ini.LoadConfig("BotToken");
                settings.NickName = Helper.Ini.LoadConfig("NickName");
                settings.End = Helper.Ini.LoadConfig("End");
                settings.Start = Helper.Ini.LoadConfig("Start");
                settings.Delay = double.Parse(Helper.Ini.LoadConfig("Delay"));

                WriteColoredLine("Configuration loaded successfully", ConsoleColor.Green);
                DisplayConfiguration();
            }
            catch (Exception ex)
            {
                WriteColoredLine($"Error Reading Settings File: {ex.Message}", ConsoleColor.Red);
                return;
            }

            WriteColoredLine($"\nWelcome {settings.NickName}!", ConsoleColor.Green);
        }

        #region Console Helper Methods

        private static void WriteColoredLine(string text, ConsoleColor color)
        {
            var originalColor = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {text}");
            Console.ForegroundColor = originalColor;
        }

        private static void WriteHeader(string title)
        {
            Console.WriteLine();
            WriteColoredLine(new string('=', 60), ConsoleColor.Cyan);
            WriteColoredLine($" {title.ToUpper()}", ConsoleColor.White);
            WriteColoredLine(new string('=', 60), ConsoleColor.Cyan);
            Console.WriteLine();
        }

        private static void WriteProgress(int current, int total, string itemName)
        {
            double percentage = (double)current / total * 100;
            int barWidth = 30;
            int filledWidth = (int)(percentage / 100 * barWidth);

            var originalColor = Console.ForegroundColor;
            Console.Write($"\r[{DateTime.Now:HH:mm:ss}] ");

            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"[{current:D3}/{total:D3}] ");

            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write(new string('█', filledWidth));
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write(new string('░', barWidth - filledWidth));

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write($" {percentage:F1}% ");

            Console.ForegroundColor = ConsoleColor.White;
            string truncatedName = itemName.Length > 25 ? itemName.Substring(0, 22) + "..." : itemName;
            Console.Write($"| {truncatedName}");

            Console.ForegroundColor = originalColor;

            if (current == total)
                Console.WriteLine(); 
        }

        private static void WriteCountdown(int seconds)
        {
            for (int i = seconds; i > 0; i--)
            {
                WriteColoredLine($"Resuming in {i} seconds... (Press any key to continue immediately)", ConsoleColor.Yellow);

                if (Console.KeyAvailable)
                {
                    Console.ReadKey(true);
                    WriteColoredLine("Countdown interrupted by user input", ConsoleColor.Green);
                    break;
                }

                Thread.Sleep(1000);
            }
        }

        private static void DisplayConfiguration()
        {
            WriteColoredLine("\nCurrent Configuration:", ConsoleColor.Cyan);
            WriteColoredLine($"  Nickname: {settings.NickName}", ConsoleColor.White);
            WriteColoredLine($"  Start Range: {settings.Start}", ConsoleColor.White);
            WriteColoredLine($"  End Range: {settings.End}", ConsoleColor.White);
            WriteColoredLine($"  Base Delay: {settings.Delay}s", ConsoleColor.White);
            WriteColoredLine($"  Chat ID: {settings.ChatID}", ConsoleColor.White);
            WriteColoredLine($"  Bot Token: {(string.IsNullOrEmpty(settings.BotToken) ? "Not Set" : "***HIDDEN***")}", ConsoleColor.White);
        }

        private static void WriteCompletionSummary(int totalProcessed, string elapsedTime, int errorCount)
        {
            WriteHeader("BATCH COMPLETION SUMMARY");
            WriteColoredLine($"Total Processed: {totalProcessed}", ConsoleColor.Green);
            WriteColoredLine($"Time Elapsed: {elapsedTime}", ConsoleColor.Cyan);
            WriteColoredLine($"Success Rate: {((double)(totalProcessed - errorCount) / totalProcessed * 100):F1}%",
                errorCount == 0 ? ConsoleColor.Green : ConsoleColor.Yellow);
            WriteColoredLine($"Errors: {errorCount}", errorCount == 0 ? ConsoleColor.Green : ConsoleColor.Red);
            WriteColoredLine(new string('-', 40), ConsoleColor.Gray);
        }

        #endregion
    }
}