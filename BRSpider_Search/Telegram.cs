using Hydra.Scrapper.Lib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BRSpider
{
    public static class Telegram
    {
        public static async Task SendMsg(string Text)
        {
            Console.ForegroundColor = ConsoleColor.Blue;
            Console.WriteLine("Reporting to Telegram");
            string botToken = Program.settings.BotToken;
            string chatId = Program.settings.ChatID;
            
            string url = $"https://api.telegram.org/bot{botToken}/sendMessage";

            using (var form = new MultipartFormDataContent())
            {
                form.Add(new StringContent(chatId), "chat_id");
                form.Add(new StringContent(Text), "text");

                var response = await Program.client.PostAsync(url, form);

                Console.WriteLine(await response.Content.ReadAsStringAsync());
            }

            Console.ResetColor();
        }

        public static async Task ErrorRepoting(string Error)
        {
            string error_msg = $"Error for user {Program.settings.NickName}\n{Error}";
            await SendMsg(error_msg);
        }

        public static async Task UploadFileAsync(string filePath)
        {
            if (!File.Exists(filePath))
            {
                await ErrorRepoting($"{filePath} is missing");
                return;
            }

            Console.ForegroundColor = ConsoleColor.DarkBlue;
            Console.WriteLine("Uploading to Telegram");
            string botToken = Program.settings.BotToken;
            string chatId = Program.settings.ChatID;

            string url = $"https://api.telegram.org/bot{botToken}/sendDocument";

            using (var form = new MultipartFormDataContent())
            using (var fileStream = System.IO.File.OpenRead(filePath))
            {
                var fileName = System.IO.Path.GetFileName(filePath);
                var fileContent = new StreamContent(fileStream);

                string caption = $"{fileName} COMPLETED BY {Program.settings.NickName}.";

                form.Add(new StringContent(chatId), "chat_id");
                form.Add(fileContent, "document", fileName);
                form.Add(new StringContent("true"), "disable_notification");

                if (caption != null)
                {
                    form.Add(new StringContent(caption), "caption");
                }

                var response = await Program.client.PostAsync(url, form);

                if (!response.IsSuccessStatusCode)
                {
                    var errorResponse = await response.Content.ReadAsStringAsync();
                    Helper.Log($"Failed to upload file to Telegram API. {errorResponse}");
                    Console.WriteLine($"Failed to upload file to Telegram API. {errorResponse}");
                }

                Console.WriteLine(await response.Content.ReadAsStringAsync());
            }

            Console.ResetColor();
        }
    }
}
