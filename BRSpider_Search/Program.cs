using Hydra.Scrapper.Lib;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;

namespace BRSpider
{
    internal class Program
    {
        public static HttpClient client = new HttpClient();
        public static Settings settings = new Settings();
        public static int StartRange = 0;
        public static int EndRange = 0;
        public static Stopwatch stopwatch = new Stopwatch();

        static async Task Main(string[] args)
        {
            if (args.Length == 0)
            {
                Startup();
            }
            else
            {
                Settings settings = new Settings();

                if (args.Length < 6)
                {
                    Console.WriteLine("Insufficient command-line arguments!");
                    return;
                }

                settings.BotToken = args[0];
                settings.ChatID = args[1];
                settings.NickName = args[2];
                settings.Start = args[3];
                settings.End = args[4];

                if (!double.TryParse(args[5], out double delay))
                {
                    Console.WriteLine("Invalid delay argument!");
                    return;
                }
                settings.Delay = delay;
            }
            await Start();

            Console.WriteLine("Hello, World!");
        }

        public static async Task Start()
        {
            int chunkSize = 10;

            int startRange = int.Parse(settings.Start);
            int endRange = int.Parse(settings.End);

            await Telegram.SendMsg($"{settings.NickName} started scrapping with the range {startRange}-{endRange}");

            for (int i = startRange; i <= endRange; i += chunkSize)
            {
                int chunkStart = i;
                int chunkEnd = i + chunkSize - 1;

                if (chunkEnd > endRange)
                { chunkEnd = endRange; }

                StartRange = chunkStart;
                EndRange = chunkEnd;
                await Scrap(chunkStart, chunkEnd);


                Console.WriteLine($"Chunk {chunkEnd} over");
                //await Telegram.UploadFileAsync($"{Helper.GetRangeFileName(StartRange, EndRange)}.srch.txt");
                //File.Delete($"{Helper.GetRangeFileName(StartRange, EndRange)}.srch.txt");
                await Helper.DelayAsync(5);
            }

            await Telegram.SendMsg($"{settings.NickName} finished scrapping with the range {startRange}-{endRange}");

        }

        public static async Task Scrap(int chunkStart, int chunkEnd)
        {
            double delay = settings.Delay;
            int successCount = 0;

            var alphabet = "abcdefghijklmnopqrstuvwxyz";

            var query = from a in alphabet
                        from b in alphabet
                        from c in alphabet
                        select "" + a + b + c;

            List<string> SearchString = query.ToList<string>();

            for (int i = chunkStart; i < chunkEnd; i++)
            {
                stopwatch.Start();
                bool taskResult = await GetHtml(SearchString[i]);

                #region inteligent delay system
                if (taskResult)
                {
                    successCount++;
                    if (successCount >= 5)
                    {
                        if (delay > 0.5) { delay -= 0.5; }
                        successCount = 0; 
                    }
                }
                else
                {
                    delay += 0.5;
                    successCount = 0; 
                }

                if (delay < settings.Delay)
                { delay = 0.5; }

                await Helper.DelayAsync(delay);
                #endregion
            }
        }

        public static async Task<bool> GetHtml(string ID)
        {
            Console.WriteLine($"Scrapping term {ID}");

            try
            {
                using (var request = new HttpRequestMessage(new HttpMethod("POST"), "https://business.egov.mv/BusinessRegistry/SearchBusinessRegistry"))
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

                    request.Content = new StringContent($"query={ID}");

                    request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/x-www-form-urlencoded; charset=UTF-8");
                    var response = await client.SendAsync(request);
                    string data = await response.Content.ReadAsStringAsync();

                    data = MinifyHtmlRegex(data);

                    if (data.Contains("<div class=\"alert alert-danger mt-4\" role=\"alert\">\r\nWe couldn&#39;t find any results matching your search.\r\n</div>")) ;
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"No data for {ID}");
                        Console.ResetColor();
                    }

                    WRITE(data, $"{Helper.GetRangeFileName(StartRange, EndRange)}.srch.txt");

                    if (response.IsSuccessStatusCode)
                        return true;
                    else
                        return false;
                }
            }
            catch (Exception ex)
            {
                Helper.Log($"error on search {ID}");
                Helper.Log(ex.StackTrace);
                Console.WriteLine(ex.Message);
                await Telegram.ErrorRepoting($"error on search {ID}\n{ex.Message}");
                return false;
            }
        }


        public static string MinifyHtmlRegex(string html)
        {
            html = Regex.Replace(html, @"<!--.*?-->", "", RegexOptions.Singleline);
            html = Regex.Replace(html, @">\s+<", "><");
            html = Regex.Replace(html, @"^\s+|\s+$", "", RegexOptions.Multiline);
            html = Regex.Replace(html, @"\s{2,}", " ");
            return html.Trim();
        }

        public static void WRITE(string data, string filename)
        {
            var base64 = Helper.Base64Encode(data);
            File.AppendAllText($"{filename}", base64 + "\n");
        }

        private static void Startup()
        {
            Console.ResetColor();
            Console.WriteLine("Booting up Business Registry Scrapper");
            Console.WriteLine($"All logs will be saved to {Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log.txt")}");

            if (!File.Exists(Helper.Ini.file))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("SETTINGS FILE IS MISSING");
            }
            try
            {
                settings.ChatID = Helper.Ini.LoadConfig("ChatID");
                settings.BotToken = Helper.Ini.LoadConfig("BotToken");
                settings.NickName = Helper.Ini.LoadConfig("NickName");
                settings.End = Helper.Ini.LoadConfig("End");
                settings.Start = Helper.Ini.LoadConfig("Start");
                settings.Delay = double.Parse(Helper.Ini.LoadConfig("Delay"));
            }
            catch
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Error Reading Settings File");
            }



            Console.WriteLine($"Hello {settings.NickName}.");
        }
    }
}